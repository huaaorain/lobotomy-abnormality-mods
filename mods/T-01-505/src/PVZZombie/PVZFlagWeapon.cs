using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Harmony;
using UnityEngine;

public sealed class PVZFlagWeapon : EquipmentScriptBase
{
    private bool armed;
    private UnitModel aimedAt;
    private DamageInfo shotDamage;

    static PVZFlagWeapon()
    {
        var hook = typeof(PVZFlagWeapon).GetMethod("AtSwingFrame", BindingFlags.Public | BindingFlags.Static);
        HarmonyInstance.Create("AbnormalityTemplate.PVZZombie.Flag").Patch(
            typeof(WeaponModel).GetMethod("OnGiveDamage"), new HarmonyMethod(hook), null);
    }

    public override WeaponDamageInfo OnAttackStart(UnitModel actor, UnitModel target)
    {
        aimedAt = target;
        shotDamage = ((WeaponModel)model).GetDamage(actor).Copy();
        armed = true;
        return new WeaponDamageInfo("attack1", new[] { shotDamage.Copy() });
    }

    public static bool AtSwingFrame(WeaponModel __instance, UnitModel actor)
    {
        var flag = __instance.script as PVZFlagWeapon;
        if (flag == null) return true;
        if (flag.armed)
        {
            var target = flag.aimedAt;
            var damage = flag.shotDamage;
            flag.ResetSwing();
            var worker = actor as WorkerModel;
            if (worker != null && !worker.IsDead() && target != null)
                PVZBrainFlight.Launch(flag, worker, target, damage.Copy());
        }
        return false;
    }

    private void ResetSwing()
    {
        armed = false;
        aimedAt = null;
        shotDamage = null;
    }

    public override void OnAttackEnd(UnitModel actor, UnitModel target) { ResetSwing(); }
    public override void OnCancelWeapon(UnitModel actor) { ResetSwing(); }
    public override void OnStageStart() { ResetSwing(); }
    public override void OnStageRelease() { ResetSwing(); }
    public override void OnRelease() { ResetSwing(); }

    internal void Impact(WorkerModel actor, UnitModel target, DamageInfo dmg)
    {
        if (!target.IsAttackTargetable()) return;
        float factor = actor.GetDamageFactorByEquipment() * actor.GetDamageFactorBySefiraAbility() * GetReinforcementDmg();
        dmg.min *= factor;
        dmg.max *= factor;
        // Keep the ordinary outgoing armor, gift and status modifiers before the victim's damage pipeline.
        var gear = actor.Equipment;
        var armor = gear.armor == null ? null : gear.armor.script;
        bool apply = armor == null || armor.OnGiveDamage(actor, target, ref dmg);
        if (gear.gifts != null && !gear.gifts.OnGiveDamage(actor, target, ref dmg)) apply = false;
        var buffs = new List<UnitBuf>(actor.GetUnitBufList());
        foreach (var buff in buffs)
            if (!buff.OnGiveDamage(actor, target, ref dmg)) apply = false;
        if (!apply) return;
        target.TakeDamage(actor, dmg);
        if (armor != null) armor.OnGiveDamageAfter(actor, target, dmg);
        foreach (var buff in buffs) buff.OnGiveDamageAfter(actor, target, dmg);
        var weapon = (WeaponModel)model;
        var dir = target.GetCurrentViewPosition().x < actor.GetCurrentViewPosition().x ? UnitDirection.LEFT : UnitDirection.RIGHT;
        weapon.InvokeEffect(target, dmg, dir);
    }
}

public sealed class PVZBrainFlight : MonoBehaviour
{
    private static Sprite brain;
    private static bool missingSpriteReported;
    private PVZFlagWeapon flag;
    private WorkerModel actor;
    private UnitModel target;
    private PassageObjectModel passage;
    private Vector3 start;
    private Vector3 lastAim;
    private float scale;
    private float age;
    private float duration;
    private DamageInfo damage;
    private bool finished;

    private static Sprite GetSprite()
    {
        if (brain != null) return brain;
        foreach (var entry in Add_On.instance.DirList)
        {
            var path = Path.Combine(entry.FullName, "Equipment/Effects/PVZFlagBrain.png");
            if (!File.Exists(path)) continue;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path))) { Destroy(texture); continue; }
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            brain = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 40f);
            brain.name = "PVZFlagBrain";
            return brain;
        }
        if (!missingSpriteReported)
        {
            Debug.LogError("PVZZombie: missing Equipment/Effects/PVZFlagBrain.png");
            missingSpriteReported = true;
        }
        return null;
    }

    internal static void Launch(PVZFlagWeapon flag, WorkerModel owner, UnitModel target, DamageInfo damage)
    {
        var view = owner.GetWorkerUnit();
        if (view == null || target.GetMovableNode() == null || owner.GetMovableNode() == null) return;
        var visual = view.spineRenderer != null ? view.spineRenderer.GetComponent<MeshRenderer>() : null;
        float scale = Mathf.Max(.1f, owner.GetMovableNode().currentScale);
        var direction = owner.GetMovableNode().GetDirection() == UnitDirection.LEFT ? -1f : 1f;
        var obj = new GameObject("PVZFlagBrain");
        obj.AddComponent<AbnormalityTemplate.ZombieStageObjects>();
        obj.layer = visual != null ? visual.gameObject.layer : view.gameObject.layer;
        var renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = GetSprite();
        if (visual != null) { renderer.sortingLayerID = visual.sortingLayerID; renderer.sortingOrder = visual.sortingOrder + 5; }
        renderer.flipX = direction < 0f;
        obj.transform.localScale = Vector3.one * scale;
        var flight = obj.AddComponent<PVZBrainFlight>();
        flight.flag = flag;
        flight.actor = owner;
        flight.target = target;
        flight.damage = damage;
        flight.scale = scale;
        flight.passage = owner.GetMovableNode().GetPassage();
        flight.start = owner.GetCurrentViewPosition() + scale * new Vector3(direction * .6f, 1.2f, 0);
        flight.start.z = view.transform.position.z;
        flight.lastAim = flight.Aim();
        if (!flight.HasTarget()) flight.target = null;
        flight.duration = Mathf.Clamp(Vector2.Distance(flight.start, flight.lastAim) / (16f * scale), .18f, .55f);
        obj.transform.position = flight.start;
    }

    private Vector3 Aim()
    {
        var aim = target.GetCurrentViewPosition();
        aim.y += .85f * Mathf.Max(.1f, target.GetMovableNode().currentScale);
        aim.z = start.z;
        return aim;
    }

    private bool HasTarget()
    {
        return target != null && target.IsAttackTargetable() && target.GetMovableNode() != null &&
               target.GetMovableNode().GetPassage() == passage;
    }

    private void Update()
    {
        if (finished || Time.deltaTime <= 0f) return;
        if (GameManager.currentGameManager == null || GameManager.currentGameManager.state == GameState.STOP)
        { Destroy(gameObject); return; }
        if (GameManager.currentGameManager.state != GameState.PLAYING) return;
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / duration);
        if (HasTarget())
        {
            var next = Aim();
            if (Vector2.Distance(lastAim, next) <= 3f * scale) lastAim = next;
            else target = null;
        }
        else target = null;
        transform.position = Vector3.Lerp(start, lastAim, t) + Vector3.up * (4f * t * (1f - t) * .6f * scale);
        transform.rotation = Quaternion.Euler(0f, 0f, (lastAim.x >= start.x ? -1f : 1f) * 32f * t);
        if (t < 1f) return;
        finished = true;
        Destroy(gameObject);
        if (HasTarget() && !actor.IsDead()) flag.Impact(actor, target, damage);
    }
}
