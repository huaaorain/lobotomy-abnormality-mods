using System;
using System.Collections.Generic;
using UnityEngine;

namespace AbnormalityTemplate
{
    // One shortest-path search per steering update, shared by every worker and corpse.
    // The effect only visits public map nodes. It is never registered as a unit.
    internal sealed class ZombieFogRoute
    {
        private struct Visit : IComparable<Visit>
        {
            public MapNode Node;
            public float Distance;
            public int CompareTo(Visit other) { return Distance.CompareTo(other.Distance); }
        }

        internal struct Destination
        {
            public float Distance;
            public MapNode Endpoint;
            public MovableObjectNode Position;
        }

        private readonly Dictionary<MapNode, float> distances = new Dictionary<MapNode, float>();
        private readonly Dictionary<MapNode, MapNode> previous = new Dictionary<MapNode, MapNode>();
        private readonly PriorityQueue<Visit> pending = new PriorityQueue<Visit>();
        private readonly List<MapNode> path = new List<MapNode>();
        private MovableObjectNode origin;
        private MapNode walkingTo, elevatorVia;
        private ElevatorPassageModel boarded;
        private MapEdge walkingEdge;
        private float walkingRate;

        internal static bool PublicNode(MapNode node)
        {
            if (node == null || !node.activate || node.isTemporary ||
                (node.closed && node.GetDoor() == null) ||
                (node.connectedCreature != null && node.connectedCreature.GetEntryNode() != node))
                return false;
            PassageObjectModel passage = node.GetAttachedPassage();
            return passage == null || (!passage.IsIsolate() && passage.type != PassageType.ISOLATEROOM);
        }

        internal static bool PublicPosition(MovableObjectNode position)
        {
            if (position == null)
                return false;
            if (position.currentNode != null)
                return PublicNode(position.currentNode);
            MapEdge edge = position.currentEdge;
            return edge != null && PublicNode(edge.node1) && PublicNode(edge.node2);
        }

        private static float Rate(MovableObjectNode position)
        {
            return position.edgeDirection == EdgeDirection.FORWARD ? position.edgePosRate : 1f - position.edgePosRate;
        }

        internal void Search(MovableObjectNode from)
        {
            origin = from;
            distances.Clear();
            previous.Clear();
            MapEdge edge = from.currentEdge;
            if (from.currentNode != null)
                Relax(from.currentNode, null, 0f);
            else if (edge != null)
            {
                float t = Rate(from);
                Relax(edge.node1, null, edge.cost * t);
                Relax(edge.node2, null, edge.cost * (1f - t));
            }
            while (pending.Count() > 0)
            {
                var visit = pending.Dequeue();
                if (visit.Distance > distances[visit.Node])
                    continue;
                foreach (MapEdge connection in visit.Node.GetEdges())
                    Relax(connection.ConnectedNode(visit.Node), visit.Node, visit.Distance + connection.cost);
            }
        }

        private void Relax(MapNode node, MapNode parent, float distance)
        {
            float known;
            if (!PublicNode(node) || (distances.TryGetValue(node, out known) && distance >= known))
                return;
            distances[node] = distance;
            previous[node] = parent;
            pending.Enqueue(new Visit { Node = node, Distance = distance });
        }

        internal Destination Locate(MovableObjectNode position)
        {
            var result = new Destination { Position = position, Distance = float.PositiveInfinity };
            if (!PublicPosition(position))
                return result;
            if (position.currentNode != null)
                Consider(position.currentNode, 0f, ref result);
            else
            {
                MapEdge edge = position.currentEdge;
                float t = Rate(position);
                if (origin.currentEdge == edge)
                    result.Distance = Mathf.Abs(t - Rate(origin)) * edge.cost;
                Consider(edge.node1, t * edge.cost, ref result);
                Consider(edge.node2, (1f - t) * edge.cost, ref result);
            }
            return result;
        }

        private void Consider(MapNode node, float extra, ref Destination result)
        {
            float distance;
            if (distances.TryGetValue(node, out distance) && distance + extra < result.Distance)
            {
                result.Endpoint = node;
                result.Distance = distance + extra;
            }
        }

        internal MapNode PatrolPoint()
        {
            MapNode result = null;
            int choices = 0;
            foreach (var item in distances)
            {
                MapNode node = item.Key;
                if (item.Value < 1f || node.GetAttachedPassage() == null ||
                    node.GetDoor() != null || node.GetElevator() != null)
                    continue;
                if (UnityEngine.Random.Range(0, ++choices) == 0)
                    result = node;
            }
            return result;
        }

        internal void Follow(Destination destination)
        {
            var point = destination.Position;
            path.Clear();
            for (MapNode n = destination.Endpoint; n != null; n = previous[n])
                if (n != origin.currentNode)
                    path.Add(n);
            int i = path.Count - 1;
            if (i < 0 && point.currentEdge != null)
            {
                // Both positions now lie on a single edge, or the fog is at its entrance.
                if (origin.currentEdge == point.currentEdge || origin.currentNode == point.currentEdge.node1 ||
                    origin.currentNode == point.currentEdge.node2)
                {
                    float rate = Rate(point);
                    if (walkingEdge == point.currentEdge && origin.IsMoving() && Mathf.Abs(walkingRate - rate) < .005f)
                        return;
                    walkingTo = elevatorVia = null;
                    walkingEdge = point.currentEdge;
                    walkingRate = rate;
                    origin.MoveToMovableNode(point, false);
                }
                return;
            }
            if (i < 0)
            {
                Stop();
                return;
            }
            MapNode next = path[i];
            MapNode via = null;
            if (next.GetElevator() != null && i > 0)
            {
                via = next;
                next = path[i - 1];
            }
            if (walkingTo == next && elevatorVia == via && origin.IsMoving())
                return;
            if (next.GetElevator() != null)
            {
                // The native actor can board a stationary car at its actual landing.
                // A MoveToNode ending at its hub throws MovableElevatorStuckException.
                Stop();
                origin.EnterElevator(next, origin.currentNode);
                if (origin.InElevator())
                    boarded = next.GetElevator();
                return;
            }
            walkingEdge = null;
            walkingTo = next;
            elevatorVia = via;
            origin.MoveToNode(next, false);
        }

        internal void Stop()
        {
            if (origin != null)
                origin.StopMoving();
            walkingTo = elevatorVia = null;
            walkingEdge = null;
        }

        internal bool IsRiding(MovableObjectNode actor)
        {
            return boarded != null && actor.InElevator();
        }

        internal void Step(MovableObjectNode actor, float speed)
        {
            // Pure effects have no UnitModel to call CanOpenDoor. Request only the
            // public automatic door on the immediately upcoming graph step.
            var door = walkingTo == null ? null : walkingTo.GetDoor();
            if (door != null && walkingTo.closed && actor.currentNode != null &&
                actor.currentNode.GetEdgeByNode(walkingTo) != null)
                door.TryOpen();
            actor.ProcessMoveNode(speed);
        }

        internal void Clear(MovableObjectNode actor)
        {
            if (IsRiding(actor))
                boarded.OnUnitExit(actor);
            boarded = null;
            Stop();
            origin = null;
            distances.Clear();
            previous.Clear();
            path.Clear();
        }
    }
}
