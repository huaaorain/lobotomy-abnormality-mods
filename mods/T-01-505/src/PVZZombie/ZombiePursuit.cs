using System.Collections.Generic;
using UnityEngine;

namespace AbnormalityTemplate
{
    internal sealed class ZombiePursuit
    {
        private const float DecisionInterval = 0.25f;
        internal const float BiteDuration = 1.0f;
        private const float BlastDelay = 5f;
        private const float CollisionCooldown = 1.5f;
        private readonly HashSet<WorkerModel> touching = new HashSet<WorkerModel>();
        private readonly HashSet<WorkerModel> currentContacts = new HashSet<WorkerModel>();
        private readonly Dictionary<WorkerModel, float> lastCollision = new Dictionary<WorkerModel, float>();
        private WorkerModel target;
        private ZombieForm biteForm;
        private float decisionTimer;
        private float cooldown;
        private float biteTime = -1f;
        private bool pendingTeleport;
        private bool ownsMovement;
        private float specialTime;
        private bool blastSpent;
        private float collisionTimer;
        private float elapsed;

        public float BiteProgress { get { return biteTime / BiteDuration; } }

        public void BeginForm(CreatureModel model, ZombieForm form)
        {
            Stop(model);
            if (IsBlastForm(form) && CanAct(model))
                model.GetMovableNode().StopMoving();
        }

        public void Tick(CreatureModel model, ZombieForm form, float deltaTime, bool allowNewAttack = true)
        {
            if (!CanAct(model))
            {
                Stop(model);
                return;
            }

            elapsed += deltaTime;
            if (!allowNewAttack && biteTime < 0f && form.AttackInterval == 0f)
                return;
            if (IsBlastForm(form) && biteTime < 0f)
            {
                TickBlast(model, form, deltaTime);
                return;
            }

            float previousCooldown = cooldown;
            cooldown -= deltaTime;
            bool driving = form.Key == "ice_car" && biteTime < 0f;
            if (driving)
            {
                collisionTimer -= deltaTime;
                if (collisionTimer <= 0f)
                {
                    collisionTimer = 0.1f;
                    CheckCollisions(model);
                    if (!CanAct(model))
                        return;
                }
            }

            if (biteTime >= 0f)
            {
                float previous = biteTime;
                biteTime += deltaTime;
                if (previous < BiteDuration * 0.5f && biteTime >= BiteDuration * 0.5f &&
                    IsTarget(target) && ZombieContact.Touches(model, target))
                {
                    DealDamage(model, target, new DamageInfo(RwbpType.R, biteForm.DamageMin, biteForm.DamageMax), true);
                }
                if (!CanAct(model))
                {
                    Stop(model);
                    return;
                }
                if (IsTarget(target) && biteTime + 0.0001f < BiteDuration)
                    return;
                biteTime = -1f;
                biteForm = null;
                decisionTimer = 0f;
                if (pendingTeleport)
                {
                    pendingTeleport = false;
                    BeginForm(model, form);
                    TryTeleport(model);
                    return;
                }
            }

            decisionTimer -= deltaTime;
            // Recheck on cooldown expiry as well, to preserve the form's bite cadence.
            bool biteReadyNow = !driving && allowNewAttack && previousCooldown > 0.0001f && cooldown <= 0.0001f;
            if (decisionTimer > 0.0001f && !biteReadyNow)
                return;
            decisionTimer = DecisionInterval;

            MovableObjectNode actor = model.GetMovableNode();
            target = driving ? null : FindContact(model);
            if (target != null)
            {
                StopMovement(model);
                if (allowNewAttack && cooldown <= 0.0001f)
                    StartBite(model, form);
            }
            else if (!actor.IsMoving())
            {
                MapNode destination = RandomDestination(model, false);
                if (destination != null)
                {
                    actor.MoveToNode(destination, false);
                    ownsMovement = true;
                }
            }
        }

        private void StartBite(CreatureModel model, ZombieForm form)
        {
            StopMovement(model);
            model.GetMovableNode().SetDirection(target.GetCurrentViewPosition().x < model.GetCurrentViewPosition().x
                ? UnitDirection.LEFT : UnitDirection.RIGHT);
            biteTime = 0f;
            biteForm = form;
            cooldown = form.AttackInterval;
        }

        public static bool IsFrontalHit(CreatureModel model, UnitModel attacker)
        {
            if (model == null || attacker == null || attacker == model ||
                !HasPosition(model.GetMovableNode()) || !HasPosition(attacker.GetMovableNode()))
                return false;
            float dx = attacker.GetCurrentViewPosition().x - model.GetCurrentViewPosition().x;
            UnitDirection direction = model.GetMovableNode().GetDirection();
            if (direction == UnitDirection.LEFT)
                return dx <= 0f;
            return direction == UnitDirection.RIGHT && dx >= 0f;
        }

        private static bool IsBlastForm(ZombieForm form)
        {
            return form.Key == "bungee" || form.Key == "clown";
        }

        private void TickBlast(CreatureModel model, ZombieForm form, float deltaTime)
        {
            specialTime += deltaTime;
            if (specialTime + 0.0001f < BlastDelay)
                return;
            if (!blastSpent)
            {
                blastSpent = true;
                var type = form.Key == "bungee" ? RwbpType.R : RwbpType.B;
                if (WorkerManager.instance != null)
                {
                    foreach (WorkerModel worker in WorkerManager.instance.GetWorkerList())
                    {
                        if (!CanAct(model))
                            return;
                        if (IsTarget(worker) && ZombieContact.Touches(model, worker))
                            DealDamage(model, worker, new DamageInfo(type, 200f), true);
                    }
                }
            }
            decisionTimer -= deltaTime;
            if (decisionTimer <= 0f)
            {
                decisionTimer = DecisionInterval;
                TryTeleport(model);
            }
        }

        private void CheckCollisions(CreatureModel model)
        {
            if (WorkerManager.instance == null)
                return;
            currentContacts.Clear();
            foreach (WorkerModel worker in WorkerManager.instance.GetWorkerList())
            {
                if (!CanAct(model))
                    return;
                if (!IsTarget(worker) || !ZombieContact.Touches(model, worker))
                    continue;
                currentContacts.Add(worker);
                float last;
                if (touching.Contains(worker) ||
                    (lastCollision.TryGetValue(worker, out last) && elapsed - last < CollisionCooldown))
                    continue;
                lastCollision[worker] = elapsed;
                DealDamage(model, worker, new DamageInfo(RwbpType.R, 100f), false);
                if (!worker.IsDead() && HasPosition(worker.GetMovableNode()))
                    ZombieKnockback.Push(model, worker);
            }
            touching.Clear();
            touching.UnionWith(currentContacts);
        }

        private static void DealDamage(CreatureModel model, WorkerModel worker, DamageInfo damage, bool canSpawn)
        {
            // The death callback can take the victim off the map. Snapshot the edge
            // and its interpolation direction before the hit; materialize only on a kill.
            MovableObjectNode movable = worker.GetMovableNode();
            MapNode node = movable.currentNode;
            MapEdge edge = movable.currentEdge;
            float rate = movable.edgePosRate;
            EdgeDirection direction = movable.edgeDirection;
            worker.RecentlyAttackedCreature(model);
            worker.TakeDamage(model, damage);
            if (!canSpawn || !worker.IsDead())
                return;
            var deathPosition = new MovableObjectNode(false);
            if (node != null)
                deathPosition.SetCurrentNode(node);
            else if (edge != null)
                deathPosition.SetCurrentEdge(edge, rate, direction);
            else
                return;
            var child = model as ChildCreatureModel;
            CreatureModel source = child == null ? model : child.parent;
            var script = source == null ? null : source.script as ZombieAbnormality;
            if (script != null && script.OutbreakActive)
                script.Incubate(worker, deathPosition);
        }

        private static bool CanAct(CreatureModel model)
        {
            return model != null && model.hp > 0 && model.state == CreatureState.ESCAPE &&
                   model.IsAttackTargetable() && HasPosition(model.GetMovableNode());
        }

        private static bool HasPosition(MovableObjectNode movable)
        {
            return movable != null && (movable.currentNode != null || movable.currentEdge != null);
        }

        private static bool IsTarget(WorkerModel worker)
        {
            return worker != null && !worker.IsDead() &&
                   worker.IsAttackTargetable() && HasPosition(worker.GetMovableNode());
        }

        private WorkerModel FindContact(CreatureModel model)
        {
            if (WorkerManager.instance == null)
                return null;
            List<WorkerModel> workers = WorkerManager.instance.GetWorkerList();
            WorkerModel best = null;
            float bestDistance = float.PositiveInfinity;
            Vector3 position = model.GetCurrentViewPosition();
            // An employee within reach takes priority even if another floor is
            // closer on screen. Keep the current target only to break equal distances.
            foreach (WorkerModel worker in workers)
            {
                if (!IsTarget(worker) || !ZombieContact.Touches(model, worker))
                    continue;
                float distance = (worker.GetCurrentViewPosition() - position).sqrMagnitude;
                if (distance < bestDistance || (distance == bestDistance && worker == target))
                {
                    bestDistance = distance;
                    best = worker;
                }
            }
            return best;
        }

        public void OnShapeChanged(CreatureModel model, ZombieForm form)
        {
            if (!CanAct(model))
                return;
            // The controller normally waits with allowNewAttack=false until the
            // current bite ends. Also tolerate a direct switch from an extension.
            if (biteTime >= 0f)
            {
                pendingTeleport = true;
                return;
            }
            BeginForm(model, form);
            TryTeleport(model);
        }

        public bool TryTeleport(CreatureModel model)
        {
            if (!CanAct(model))
                return false;
            MapNode destination = RandomDestination(model, true);
            if (destination == null)
                return false;
            Vector3 origin = model.GetCurrentViewPosition();
            StopMovement(model);
            model.SetCurrentNode(destination);
            Vector3 arrival = model.GetCurrentViewPosition();
            if ((arrival - origin).sqrMagnitude <= 0.000001f)
                return false;
            target = null;
            decisionTimer = 0f;
            specialTime = 0f;
            blastSpent = false;
            ZombieEffects.Teleport(model, origin);
            ZombieEffects.Teleport(model, arrival);
            return true;
        }

        // Draw from the map itself. Employee positions only verify that a teleport
        // destination can be reached for suppression; they never rank destinations.
        private static MapNode RandomDestination(CreatureModel model, bool teleport)
        {
            if (MapGraph.instance == null)
                return null;
            var origins = new List<MovableObjectNode>();
            if (teleport)
            {
                if (AgentManager.instance == null)
                    return null;
                foreach (AgentModel agent in AgentManager.instance.GetAgentList())
                {
                    if (!IsTarget(agent) || agent.IsPanic() || agent.CannotControll() || agent.IsStunned())
                        continue;
                    MovableObjectNode node = agent.GetMovableNode();
                    if (!node.isBlocked && !node.InElevator())
                        origins.Add(node);
                }
            }
            else
            {
                var actor = model.GetMovableNode();
                if (model is ChildCreatureModel)
                {
                    // A worker can die at a containment threshold or partway through its door.
                    // Walk out one ordinary edge at a time before drawing a roaming destination.
                    var step = StepOutOfContainment(actor);
                    if (step != null)
                        return step;
                }
                origins.Add(actor);
            }
            if (origins.Count == 0)
                return null;

            var destination = DrawDestination(model.GetMovableNode(), origins);
            if (destination == null && !teleport)
                destination = AdjacentPublicWaypoint(model.GetMovableNode());
            return destination;
        }

        private static bool IsPublicWaypoint(MapNode node, PassageObjectModel passage)
        {
            return node != null && node.activate && !node.closed && !node.isTemporary &&
                   node.GetTeleportNodes().Length == 0 && node.GetAttachedPassage() == passage;
        }

        internal static MapNode AdjacentPublicWaypoint(MovableObjectNode actor)
        {
            // Some short corridors are divided by a containment entrance and contain
            // no eligible distant destination. Staff still walk along these road segments.
            var passage = actor.GetPassage();
            if (passage == null || passage.IsIsolate() || passage.type == PassageType.ISOLATEROOM)
                return null;
            if (actor.currentNode == null)
            {
                var edge = actor.currentEdge;
                if (!IsStaffEdge(edge))
                    return null;
                var ahead = actor.edgeDirection == EdgeDirection.FORWARD ? edge.node2 : edge.node1;
                if (IsPublicWaypoint(ahead, passage))
                    return ahead;
                var other = edge.ConnectedNode(ahead);
                return IsPublicWaypoint(other, passage) ? other : null;
            }
            var neighbors = new List<MapNode>();
            foreach (var edge in actor.currentNode.GetEdges())
            {
                if (!IsStaffEdge(edge))
                    continue;
                var next = edge.ConnectedNode(actor.currentNode);
                if (IsPublicWaypoint(next, passage) &&
                    (next.GetPosition() - actor.currentNode.GetPosition()).sqrMagnitude > .0001f)
                    neighbors.Add(next);
            }
            return neighbors.Count == 0 ? null : neighbors[Random.Range(0, neighbors.Count)];
        }

        private static MapNode StepOutOfContainment(MovableObjectNode actor)
        {
            MapNode start = actor.currentNode;
            if (start == null)
            {
                MapEdge edge = actor.currentEdge;
                if (!IsStaffEdge(edge) || (IsStaffNode(edge.node1) && IsStaffNode(edge.node2)))
                    return null;
                if (IsStaffNode(edge.node1)) return edge.node1;
                if (IsStaffNode(edge.node2)) return edge.node2;
                // Both ends are private. Finish the current segment before seeking the exit.
                return actor.edgeDirection == EdgeDirection.FORWARD ? edge.node2 : edge.node1;
            }
            if (IsStaffNode(start) || !start.activate || start.closed || start.isTemporary)
                return null;

            var search = new Queue<MapNode>();
            var firstStep = new Dictionary<MapNode, MapNode>();
            search.Enqueue(start);
            firstStep.Add(start, null);
            var room = start.GetAttachedPassage();
            while (search.Count > 0)
            {
                var current = search.Dequeue();
                foreach (MapEdge edge in current.GetEdges())
                {
                    if (!IsStaffEdge(edge))
                        continue;
                    var next = edge.ConnectedNode(current);
                    if (next == null || !next.activate || next.closed || next.isTemporary ||
                        next.GetTeleportNodes().Length != 0 || firstStep.ContainsKey(next))
                        continue;
                    var step = current == start ? next : firstStep[current];
                    if (IsStaffNode(next))
                        return step;
                    // Traverse private nodes in the birth room or its own doorway only.
                    if (next.GetAttachedPassage() != room &&
                        (start.connectedCreature == null || start.connectedCreature != next.connectedCreature))
                        continue;
                    firstStep.Add(next, step);
                    search.Enqueue(next);
                }
            }
            return null;
        }

        internal static MapNode DrawDestination(MovableObjectNode actor, List<MovableObjectNode> origins, bool allowRoomEntrance = false)
        {
            var candidates = new List<MapNode>();
            Vector3 position = actor.GetCurrentViewPosition();
            foreach (MapNode node in MapGraph.instance.GetGraphNodes())
                if (IsStaffNode(node) && IsLanding(node) && node != actor.currentNode &&
                    (node.GetPosition() - position).sqrMagnitude > 0.01f)
                    candidates.Add(node);
            for (int remaining = candidates.Count; remaining > 0; remaining--)
            {
                int index = Random.Range(0, remaining);
                MapNode candidate = candidates[index];
                candidates[index] = candidates[remaining - 1];
                foreach (MovableObjectNode origin in origins)
                    if (HasSuppressionRoute(origin, candidate, allowRoomEntrance))
                        return candidate;
            }
            return null;
        }

        private static bool IsStaffEdge(MapEdge edge)
        {
            // These are the ordinary edge types in BaseMapGraph. Special or
            // mod-defined connections without a staff traversal contract are skipped.
            return edge != null && (edge.type == "road" || edge.type == "door");
        }

        internal static bool IsStaffNode(MapNode node, bool allowRoomEntrance = false)
        {
            if (node == null || !node.activate || node.closed || node.isTemporary ||
                node.GetTeleportNodes().Length != 0)
                return false;
            // A containment entrance lies on the through road. Fog can cross it to
            // follow staff on the far side, while landing/roaming still excludes it.
            if (node.connectedCreature != null &&
                (!allowRoomEntrance || node.connectedCreature.GetEntryNode() != node))
                return false;
            PassageObjectModel passage = node.GetAttachedPassage();
            return passage == null || (!passage.IsIsolate() && passage.type != PassageType.ISOLATEROOM);
        }

        internal static bool HasSuppressionRoute(MovableObjectNode origin, MapNode goal, bool allowRoomEntrance = false)
        {
            if (origin.currentNode != null)
                return HasStaffPath(origin.currentNode, goal, allowRoomEntrance);
            // MoveToNode compares A* from both ends of a moving worker's edge.
            // Verify both options so either choice is safe.
            MapEdge edge = origin.currentEdge;
            return IsStaffEdge(edge) && HasStaffPath(edge.node1, goal, allowRoomEntrance) &&
                   HasStaffPath(edge.node2, goal, allowRoomEntrance);
        }

        private static bool HasStaffPath(MapNode start, MapNode goal, bool allowRoomEntrance)
        {
            if (!IsStaffNode(start, allowRoomEntrance))
                return false;
            if (start == goal)
                return true;
            PathResult path = GraphAstar.SearchPath(start, goal, false);
            if (path == null || path.pathEdges == null || path.pathEdges.Length == 0)
                return false;
            MapNode node = start;
            foreach (MapEdge edge in path.pathEdges)
            {
                if (!IsStaffEdge(edge))
                    return false;
                node = edge.ConnectedNode(node);
                if (!IsStaffNode(node, allowRoomEntrance))
                    return false;
            }
            return node == goal;
        }

        private static bool IsLanding(MapNode node)
        {
            PassageObjectModel passage = node.GetAttachedPassage();
            return passage != null && node.GetDoor() == null && node.GetElevator() == null &&
                   (passage.type == PassageType.HORIZONTAL || passage.type == PassageType.DEPARTMENT ||
                    passage.type == PassageType.SEFIRA);
        }

        private void StopMovement(CreatureModel model)
        {
            if (ownsMovement && model != null && model.GetMovableNode() != null &&
                model.state != CreatureState.SUPPRESSED_RETURN)
                model.GetMovableNode().StopMoving();
            ownsMovement = false;
        }

        public void Stop(CreatureModel model)
        {
            StopMovement(model);
            target = null;
            pendingTeleport = false;
            biteTime = -1.0f;
            decisionTimer = 0;
            cooldown = 0;
            biteForm = null;
            blastSpent = false;
            specialTime = 0f;
            collisionTimer = 0f;
            elapsed = 0f;
            touching.Clear();
            currentContacts.Clear();
            lastCollision.Clear();
        }
    }
}
