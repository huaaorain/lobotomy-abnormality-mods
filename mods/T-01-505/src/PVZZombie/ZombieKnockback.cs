using UnityEngine;

namespace AbnormalityTemplate
{
    internal static class ZombieKnockback
    {
        private const float Distance = 4f;

        // Move along floor edges only. Changing the real map position preserves the
        // victim's existing command and lets it resume its route after the impact.
        public static void Push(CreatureModel car, WorkerModel worker)
        {
            MovableObjectNode movable = worker.GetMovableNode();
            PassageObjectModel passage = movable.GetPassage();
            if (passage == null || passage != car.GetMovableNode().GetPassage())
                return;
            Vector3 position = worker.GetCurrentViewPosition();
            float dx = position.x - car.GetCurrentViewPosition().x;
            bool right = dx == 0f ? car.GetMovableNode().GetDirection() != UnitDirection.LEFT : dx > 0;
            float remaining = DistanceUnitUtil.GameToUnity(Distance) * movable.currentScale;
            MapNode node = movable.currentNode;
            MapEdge edge = movable.currentEdge;

            while (remaining > 0.0001f)
            {
                if (edge == null)
                    edge = NextEdge(node, passage, right);
                if (!IsFloorEdge(edge, passage))
                    return;
                bool forward = (edge.node2.GetPosition().x > edge.node1.GetPosition().x) == right;
                MapNode end = forward ? edge.node2 : edge.node1;
                Vector3 endPosition = end.GetPosition();
                float segment = Vector3.Distance(position, endPosition);
                if (remaining < segment)
                {
                    float edgeLength = Vector3.Distance(edge.node1.GetPosition(), edge.node2.GetPosition());
                    float rate = 1f - (segment - remaining) / edgeLength;
                    movable.StopMoving();
                    movable.SetCurrentEdge(edge, Mathf.Clamp01(rate),
                        forward ? EdgeDirection.FORWARD : EdgeDirection.BACKWARD);
                    return;
                }
                movable.StopMoving();
                movable.SetCurrentNode(end);
                remaining -= segment;
                node = end;
                position = endPosition;
                edge = null;
            }
        }

        private static MapEdge NextEdge(MapNode node, PassageObjectModel passage, bool right)
        {
            if (node == null)
                return null;
            foreach (MapEdge edge in node.GetEdges())
            {
                if (!IsFloorEdge(edge, passage))
                    continue;
                MapNode other = edge.ConnectedNode(node);
                if (other != null && (other.GetPosition().x > node.GetPosition().x) == right)
                    return edge;
            }
            return null;
        }

        private static bool IsFloorEdge(MapEdge edge, PassageObjectModel passage)
        {
            if (edge == null || edge.type != "road" || !SafeEnd(edge.node1, passage) ||
                !SafeEnd(edge.node2, passage))
                return false;
            return Mathf.Abs(edge.node1.GetPosition().x - edge.node2.GetPosition().x) > 0.0001f;
        }

        private static bool SafeEnd(MapNode node, PassageObjectModel passage)
        {
            return node != null && node.activate && !node.isTemporary && !node.closed &&
                   node.GetTeleportNodes().Length == 0 && node.GetElevator() == null &&
                   node.GetAttachedPassage() == passage;
        }
    }
}
