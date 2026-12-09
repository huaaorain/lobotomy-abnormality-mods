"""Verify one formal release package and render its localized release catalog."""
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
BEGIN = "<!-- release-catalog:start -->"
END = "<!-- release-catalog:end -->"
LEGACY_BEGIN = "<!-- mod-versions:start -->"
LEGACY_END = "<!-- mod-versions:end -->"
PAGES = {
    "README.md": ("版本", "发布日期", "安装包", "发布说明", "SHA-256"),
    "README.zh-TW.md": ("版本", "發布日期", "安裝包", "發行說明", "SHA-256"),
    "README.en.md": ("Version", "Release date", "Package", "Release notes", "SHA-256"),
}
DETAILS = {"README.md": "查看", "README.zh-TW.md": "查看", "README.en.md": "Details"}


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


def render(doc, rows, repo, headings, filename):
    if doc.count(BEGIN) != 1 or doc.count(END) != 1:
        raise ValueError("Missing or repeated download-table markers")
    first, rest = doc.split(BEGIN)
    _, last = rest.split(END)
    lines = ["| " + " | ".join(headings) + " |", "|---|---|---|---|---|"]
    for row in rows:
        release_url = f"https://github.com/{repo}/releases/tag/{row['tag']}"
        download_url = f"https://github.com/{repo}/releases/download/{row['tag']}/{row['asset']}"
        lines.append(
            f"| {row['version']} | {row['date']} | [{row['asset']}]({download_url}) "
            f"| [{DETAILS[filename]}]({release_url}) | `{row['sha256']}` |"
        )
    rendered = first + BEGIN + "\n\n" + "\n".join(lines) + "\n\n" + END + last
    if rendered.count(LEGACY_BEGIN) == 1 and rendered.count(LEGACY_END) == 1:
        start = rendered.index(LEGACY_BEGIN)
        end = rendered.index(LEGACY_END) + len(LEGACY_END)
        section = rendered.rfind("\n## ", 0, start)
        catalog_end = rendered.rfind(END, 0, start)
        if section > catalog_end:
            rendered = rendered[:section].rstrip() + "\n\n" + rendered[end:].lstrip()
        else:
            rendered = rendered[:start] + rendered[end:]
    return rendered


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mod", help="Mod folder name inside mods/")
    parser.add_argument("--version", required=True, help="Formal release version, for example 0.1.0")
    parser.add_argument("--source", type=Path, help="Local directory with original ZIPs, default is release-build/packages")
    parser.add_argument("--stage", action="store_true", help="Copy verified originals to release-build/packages")
    parser.add_argument("--write", action="store_true", help="Record this uploaded release and update localized release tables")
    parser.add_argument("--tag", help="This mod's release tag for a newly uploaded package")
    parser.add_argument("--date", help="Publication date in YYYY-MM-DD format for a new release")
    args = parser.parse_args()
    if not re.fullmatch(r"[A-Za-z0-9_-]+", args.mod):
        parser.error("Invalid mod folder name")
    if not re.fullmatch(r"\d+\.\d+\.\d+", args.version):
        parser.error("Version must use MAJOR.MINOR.PATCH format")
    if args.tag and not re.fullmatch(r"[A-Za-z0-9._-]+", args.tag):
        parser.error("Invalid release tag")
    if args.date and not re.fullmatch(r"\d{4}-\d{2}-\d{2}", args.date):
        parser.error("Date must use YYYY-MM-DD format")
    folder = ROOT / "mods" / args.mod
    catalog = folder / "versions.json"
    cfg = json.loads(catalog.read_text(encoding="utf-8"))
    dest = ROOT / "release-build" / "packages"
    source = args.source if args.source else dest
    known = {r["version"]: r for r in cfg["versions"]}
    path = source / f"{cfg['package']}-{args.version}.zip"
    if not path.is_file():
        parser.error(f"Formal release package not found: {path}")
    row = validate_package(path, cfg)
    existing = known.get(args.version)
    if existing:
        for key in ("asset", "size", "sha256", "files", "declaredVersion", "code", "risk"):
            if row.get(key) != existing.get(key):
                parser.error(f"A published archive changed: {path.name}")
        if args.tag and args.tag != existing["tag"]:
            parser.error(f"Published tag mismatch for {args.version}")
        if args.date and args.date != existing["date"]:
            parser.error(f"Published date mismatch for {args.version}")
        row = existing
    else:
        if args.write:
            if not args.tag or not args.date:
                parser.error(f"New release {args.version} needs --tag and --date")
            expected_tag = cfg["tag_prefix"] + args.version
            if args.tag != expected_tag:
                parser.error(f"Expected this mod's tag {expected_tag}")
            row["tag"] = args.tag
            row["date"] = args.date
    if args.stage:
        dest.mkdir(parents=True, exist_ok=True)
        target = dest / path.name
        expected = row["sha256"]
        if target.resolve() != path.resolve():
            if target.exists() and digest(target) != expected:
                parser.error(f"Existing staged archive differs: {target.name}")
            if not target.exists():
                shutil.copyfile(path, target)
            if digest(target) != expected:
                parser.error(f"Staging verification failed: {target.name}")
    rows = dict(known)
    if args.write:
        rows[args.version] = row
        cfg["versions"] = sorted(rows.values(), key=lambda r: tuple(map(int, r["version"].split("."))), reverse=True)
    for filename, headings in PAGES.items():
        page = folder / filename
        before = page.read_text(encoding="utf-8")
        after = render(before, cfg["versions"] if args.write else list(known.values()), cfg["repository"], headings, filename)
        if args.write:
            page.write_text(after, encoding="utf-8", newline="\n")
        elif existing and before != after:
            parser.error(f"{page.name}: download table is stale")
    if args.write:
        catalog.write_text(json.dumps(cfg, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")
    print(f"{args.mod}: verified {path.name}; {len(cfg['versions'])} formal release(s) in the catalog")


if __name__ == "__main__":
    main()
