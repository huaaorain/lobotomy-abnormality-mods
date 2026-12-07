using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

namespace AbnormalityTemplate
{
    internal sealed class ZombieFog
    {
        private const float LivingDelay = 10f;
        private const float CorpseDelay = 20f;
        private const float DriftSpeed = 1.8f;
        private const float VisualHeightScale = .65f;
        private const float FadeSeconds = .65f;
        private sealed class Exposure
        {
            public WorkerModel Worker;
            public float Elapsed;
            public bool IsCorpse;
        }

        private readonly List<Exposure> exposed = new List<Exposure>();
        private readonly ZombieCorpses corpses = new ZombieCorpses();
        private MovableObjectNode drift;
        private WorkerModel target;
        private bool followingCorpse;
        private readonly ZombieFogRoute route = new ZombieFogRoute();
        private MovableObjectNode patrol;
        private SkeletonAnimation cloud;
        private float age, retry, fade, radius;
        private int conversions;
        public bool Releasing { get; private set; }

        public void Start(CreatureModel owner)
        {
            MapNode door = owner.GetEntryNode();
            if (door == null || Releasing)
                return;
            Releasing = true;
            drift = new MovableObjectNode(false);
            drift.SetCurrentNode(door);
            drift.SetTeleportable(false);
            age = retry = fade = radius = 0f;
            conversions = 0;
        }

        private bool IsTracked(WorkerModel worker)
        {
            foreach (Exposure item in exposed)
                if (item.Worker == worker)
                    return true;
            return false;
        }

        public void Dissipate()
        {
            if (!Releasing)
                return;
            Releasing = false;
            exposed.Clear();
            corpses.Clear();
            followingCorpse = false;
            route.Clear(drift);
            drift = null;
            target = null;
            patrol = null;
            fade = FadeSeconds;
        }

        public void Clear()
        {
            Dissipate();
            if (cloud != null)
            {
                cloud.gameObject.SetActive(false);
                Object.Destroy(cloud.gameObject);
            }
            cloud = null;
            age = retry = fade = radius = 0f;
            conversions = 0;
        }

        public void Tick(CreatureModel owner, float dt)
        {
            if (!Releasing)
            {
                if (cloud == null)
                    return;
                fade -= dt;
                cloud.skeleton.A = Mathf.Clamp01(fade / FadeSeconds);
                if (fade <= 0f)
                {
                    Object.Destroy(cloud.gameObject);
                    cloud = null;
                }
                return;
            }

            Advance(owner, dt);
            corpses.FindInPassage(drift.GetPassage());
            for (int i = exposed.Count - 1; i >= 0; i--)
            {
                Exposure item = exposed[i];
                WorkerModel worker = item.Worker;
                MovableObjectNode body = null;
                bool inContact = item.IsCorpse
                    ? corpses.Local.TryGetValue(worker, out body) && Inside(body)
                    : InContact(worker);
                if (!inContact)
                {
                    exposed.RemoveAt(i);
                    continue;
                }

                int lastSecond = Mathf.FloorToInt(item.Elapsed + .0001f);
                item.Elapsed += dt;
                bool due = item.Elapsed + .0001f >= (item.IsCorpse ? CorpseDelay : LivingDelay);
                // Death can detach the movement node. Only a completed contact needs a snapshot.
                var position = due ? Snapshot(body ?? worker.GetMovableNode()) : null;
                if (!item.IsCorpse && Mathf.FloorToInt(item.Elapsed + .0001f) > lastSecond)
                    worker.TakeDamage(owner, new ZombieFogDamage());
                if (!Releasing)
                    return;
                if (!due)
                {
                    if (!item.IsCorpse && worker.IsDead())
                        exposed.RemoveAt(i);
                    continue;
                }
                exposed.RemoveAt(i);
                if (!worker.IsDead())
                    worker.Die();
                if (!Releasing)
                    return;
                if (!worker.IsDead() || !ZombieBrood.SpawnAt(owner, position))
                    continue;
                ZombieCorpses.Consume(worker, position);
                corpses.Local.Remove(worker);
                conversions++;
                retry = 0f;
                UpdateCloud(owner);
                if (conversions == 3)
                {
                    Dissipate();
                    owner.Escape();
                    return;
                }
            }

            // First contact starts at zero. Only intervals between consecutive in-fog samples count.
            foreach (WorkerModel worker in WorkerManager.instance.GetWorkerList())
                if ((worker is AgentModel || worker is OfficerModel) && !IsTracked(worker) && InContact(worker))
                    exposed.Add(new Exposure { Worker = worker });
            foreach (var entry in corpses.Local)
                if (!IsTracked(entry.Key) && Inside(entry.Value))
                    exposed.Add(new Exposure { Worker = entry.Key, IsCorpse = true });
        }

        private bool InContact(WorkerModel worker)
        {
            return !worker.invincible && !worker.IsDead() && worker.IsAttackTargetable() && Inside(worker);
        }

        private static MovableObjectNode Snapshot(MovableObjectNode node)
        {
            var position = new MovableObjectNode(false);
            if (node.currentNode != null)
                position.SetCurrentNode(node.currentNode);
            else if (node.currentEdge != null)
                position.SetCurrentEdge(node.currentEdge, node.edgePosRate, node.edgeDirection);
            return position;
        }

        private bool Inside(WorkerModel worker)
        {
            return Inside(worker.GetMovableNode());
        }

        private bool Inside(MovableObjectNode other)
        {
            if (other == null || drift.GetPassage() == null || drift.GetPassage() != other.GetPassage())
                return false;
            Vector2 delta = other.GetCurrentViewPosition() - drift.GetCurrentViewPosition();
            return delta.sqrMagnitude <= radius * radius &&
                   ((drift.currentNode != null && drift.currentNode == other.currentNode) ||
                    (drift.currentEdge != null && drift.currentEdge == other.currentEdge) ||
                    MovableObjectNode.CheckConnectedInPassage(drift, other));
        }

        private void Steer()
        {
            // Complete boarding and the native cross-floor step before issuing another command.
            if (drift.IsNextElevator || route.IsRiding(drift))
                return;
            route.Search(drift);
            var best = new ZombieFogRoute.Destination { Distance = float.PositiveInfinity };
            target = null;
            followingCorpse = false;
            foreach (var worker in WorkerManager.instance.GetWorkerList())
            {
                if (!(worker is AgentModel || worker is OfficerModel) || worker.invincible ||
                    worker.IsDead() || !worker.IsAttackTargetable())
                    continue;
                var candidate = route.Locate(worker.GetMovableNode());
                if (candidate.Distance < best.Distance)
                {
                    best = candidate;
                    target = worker;
                }
            }
            if (target == null)
            {
                foreach (var position in corpses.Available)
                {
                    if (position == null || position.GetPassage() == null)
                        continue;
                    var candidate = route.Locate(position);
                    if (candidate.Distance < best.Distance)
                    {
                        best = candidate;
                        followingCorpse = true;
                    }
                }
            }
            if (target != null || followingCorpse)
            {
                patrol = null;
                Vector2 delta = best.Position.GetCurrentViewPosition() - drift.GetCurrentViewPosition();
                if (Inside(best.Position) && delta.sqrMagnitude <= .25f * radius * radius)
                    route.Stop();
                else
                    route.Follow(best);
                return;
            }
            if (patrol != null)
                best = route.Locate(patrol);
            if (patrol == null || float.IsInfinity(best.Distance) || best.Distance < .05f)
            {
                var next = route.PatrolPoint();
                if (next == null)
                {
                    patrol = null;
                    route.Stop();
                    return;
                }
                if (patrol == null)
                    patrol = new MovableObjectNode(false);
                patrol.SetCurrentNode(next);
                best = route.Locate(patrol);
            }
            route.Follow(best);
        }

        private void Advance(CreatureModel owner, float dt)
        {
            age += dt;
            retry -= dt;
            if (retry <= 0f)
            {
                retry = .5f;
                corpses.FindOnMap();
                Steer();
            }
            route.Step(drift, DriftSpeed);
            UpdateCloud(owner);
        }

        private void UpdateCloud(CreatureModel owner)
        {
            float scale = Mathf.Max(.1f, drift.currentScale);
            radius = Mathf.Lerp(1.5f, 5f, Mathf.Clamp01(age / 4f)) * scale * (1 << conversions);
            if (cloud == null)
                cloud = ZombieEffects.BeginMist(owner);
            if (cloud == null)
                return;
            Vector3 position = drift.GetCurrentViewPosition();
            // The Spine attachment is centered. Anchor its lower edge to the
            // passage floor so the far half of the cloud cannot show beneath it.
            position.y += radius * (104f / 160f) * VisualHeightScale;
            position.z = cloud.transform.position.z;
            cloud.transform.position = position;
            // The skeleton is 160 pixels wide at .01 units/pixel and 2.7 root scale.
            float size = 2f * radius / (160f * .01f * 2.7f);
            cloud.transform.localScale = new Vector3(size, size * VisualHeightScale, 1f);
            cloud.skeleton.A = Mathf.Clamp01(age * 2f);
        }
    }
}
