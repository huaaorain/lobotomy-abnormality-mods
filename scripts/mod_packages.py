"""Verify and stage a mod's original packages, and render its localized download tables."""
import argparse
import hashlib
import json
import re
import shutil
import stat
from pathlib import Path
from xml.etree import ElementTree
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
BEGIN = "<!-- mod-versions:start -->"
END = "<!-- mod-versions:end -->"
PAGES = {
    "README.md": ("Mod 版本", "安装包", "文件数"),
    "README.zh-TW.md": ("Mod 版本", "安裝包", "檔案數"),
    "README.en.md": ("Mod version", "Install package", "Files"),
}


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def validate_package(path, config):
    package = config["package"]
    match = re.fullmatch(re.escape(package) + r"-(\d+\.\d+\.\d+)\.zip", path.name)
    if not match:
        raise ValueError(f"Unexpected package name: {path.name}")
    version = match[1]
    files = {}
    seen = set()
    with ZipFile(path) as archive:
        for member in archive.infolist():
            name = member.filename.replace("\\", "/")
            clean = name.removesuffix("/")
            parts = clean.split("/")
            if (parts[0] != package or any(
                not s or s in {".", ".."} or ":" in s or s.endswith((".", " "))
                or re.fullmatch(r"(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\..*)?", s, re.I)
                for s in parts
            ) or clean.casefold() in seen or member.flag_bits & 1
                or stat.S_ISLNK(member.external_attr >> 16)):
                raise ValueError(f"{path.name}: unsafe or duplicate member {name!r}")
            seen.add(clean.casefold())
            if not name.endswith("/"):
                rel = "/".join(parts[1:])
                if not any(re.fullmatch(pattern, rel) for pattern in config["allowedFiles"]):
                    raise ValueError(f"{path.name}: unreviewed archive member {name!r}")
                files[rel] = member
        bad = archive.testzip()
        if bad:
            raise ValueError(f"{path.name}: CRC mismatch in {bad}")
        def read(name):
            return archive.read(files[name])
        for rel in config["requiredFiles"]:
            if rel not in files:
                raise ValueError(f"{path.name}: missing {rel}")
        if not read(package + ".dll").startswith(b"MZ"):
            raise ValueError(f"{path.name}: missing managed DLL header")
        registrations = [n for n in files if n.startswith("Creature/CreatureList/")]
        if len(registrations) != 1:
            raise ValueError(f"{path.name}: expected one registration file")
        registration = ElementTree.fromstring(read(registrations[0])).findall("creature")
        if len(registration) != 1 or registration[0].get("id") != str(config["registrationId"]) or registration[0].get("src") != config["creatureSource"]:
            raise ValueError(f"{path.name}: wrong creature registration")
        manifest = ElementTree.fromstring(read("Info/cn/Info.xml"))
        descriptions = ["".join(n.itertext()) for n in manifest.findall("./descs/desc")]
        embedded = re.search(r"(?<![\d.])(\d+\.\d+\.\d+)(?![\d.])", descriptions[0] if descriptions else "")
        if embedded and embedded[1] != version:
            raise ValueError(f"{path.name}: manifest identifies {embedded[1]}")
        dossier = ElementTree.fromstring(read(config["dossier"]))
    return {"version": version, "asset": path.name, "size": path.stat().st_size,
            "sha256": digest(path), "files": len(files), "declaredVersion": embedded[1] if embedded else None,
            "code": dossier.findtext(".//codeNo"), "risk": dossier.findtext(".//riskLevel")}


def render(doc, rows, repo, headings):
    if doc.count(BEGIN) != 1 or doc.count(END) != 1:
        raise ValueError("Missing or repeated download-table markers")
    first, rest = doc.split(BEGIN)
    _, last = rest.split(END)
    lines = ["| " + " | ".join((*headings, "SHA-256")) + " |", "|---|---|---:|---|"]
    for row in rows:
        url = f"https://github.com/{repo}/releases/download/{row['tag']}/{row['asset']}"
        lines.append(f"| {row['version']} | [{row['asset']}]({url}) | {row['files']} | `{row['sha256']}` |")
    return first + BEGIN + "\n\n" + "\n".join(lines) + "\n\n" + END + last


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mod", help="Mod folder name inside mods/")
    parser.add_argument("--source", type=Path, help="Local directory with original ZIPs, default is release-build/packages")
    parser.add_argument("--stage", action="store_true", help="Copy verified originals to release-build/packages")
    parser.add_argument("--write", action="store_true", help="Update the catalog and localized download tables")
    parser.add_argument("--tag", help="Collection release tag for newly added packages")
    args = parser.parse_args()
    if not re.fullmatch(r"[A-Za-z0-9_-]+", args.mod):
        parser.error("Invalid mod folder name")
    if args.tag and not re.fullmatch(r"[A-Za-z0-9._-]+", args.tag):
        parser.error("Invalid release tag")
    folder = ROOT / "mods" / args.mod
    catalog = folder / "versions.json"
    cfg = json.loads(catalog.read_text(encoding="utf-8"))
    dest = ROOT / "release-build" / "packages"
    source = args.source if args.source else dest
    known = {r["version"]: r for r in cfg["versions"]}
    rows = dict(known)
    paths = sorted(source.glob(cfg["package"] + "-*.zip"))
    if not paths:
        parser.error(f"No {cfg['package']} ZIPs in {source}")
    for path in paths:
        row = validate_package(path, cfg)
        version = row["version"]
        if version in known:
            row["tag"] = known[version]["tag"]
            if row != known[version]:
                parser.error(f"An existing archive changed: {path.name}")
        else:
            if not args.write or not args.tag:
                parser.error(f"New version {version} needs --write and --tag")
            row["tag"] = args.tag
        rows[version] = row
    if not args.source:
        missing = set(known) - {p.stem.split("-")[-1] for p in paths}
        if missing:
            parser.error(f"Missing staged archives: {sorted(missing)}")
    if args.stage:
        dest.mkdir(parents=True, exist_ok=True)
        for path in paths:
            target = dest / path.name
            expected = rows[path.stem.split("-")[-1]]["sha256"]
            if target.exists() and digest(target) != expected:
                parser.error(f"Existing staged archive differs: {target.name}")
            if not target.exists():
                shutil.copyfile(path, target)
            if digest(target) != expected:
                parser.error(f"Staging verification failed: {target.name}")
    cfg["versions"] = sorted(rows.values(), key=lambda r: tuple(map(int, r["version"].split("."))), reverse=True)
    for filename, headings in PAGES.items():
        page = folder / filename
        before = page.read_text(encoding="utf-8")
        after = render(before, cfg["versions"], cfg["repository"], headings)
        if args.write:
            page.write_text(after, encoding="utf-8", newline="\n")
        elif before != after:
            parser.error(f"{page.name}: download table is stale")
    if args.write:
        catalog.write_text(json.dumps(cfg, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")
    print(f"{args.mod}: verified {len(paths)} original ZIPs; {len(rows)} catalog entries")


if __name__ == "__main__":
    main()
