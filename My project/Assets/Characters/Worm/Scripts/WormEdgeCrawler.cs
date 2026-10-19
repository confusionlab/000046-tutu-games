using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class WormEdgeCrawler : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float crawlSpeed = 1.25f;
    [SerializeField] private bool clockwise = true;
    [SerializeField] private float edgeInset = 0.05f;
    [SerializeField] private bool snapToNearestEdgeOnEnable = true;

    private SpriteRenderer wormRenderer;
    private readonly List<Vector2> localSupportPoints = new List<Vector2>(16);
    private readonly List<Vector2> physicsShapeBuffer = new List<Vector2>(16);
    private Edge currentEdge;
    private bool edgeInitialized;

    private enum Edge
    {
        Bottom,
        Right,
        Top,
        Left
    }

    private struct CameraBounds
    {
        public float Left;
        public float Right;
        public float Bottom;
        public float Top;
    }

    private void Awake()
    {
        TryGetComponent(out wormRenderer);
        CacheLocalSupportPoints();
    }

    private void OnEnable()
    {
        CacheLocalSupportPoints();

        if (snapToNearestEdgeOnEnable || !edgeInitialized)
        {
            SnapToNearestEdge();
        }
    }

    private void OnValidate()
    {
        crawlSpeed = Mathf.Max(0f, crawlSpeed);
    }

    private void Update()
    {
        Camera cam = ResolveCamera();

        if (cam == null)
        {
            return;
        }

        CacheLocalSupportPoints();

        CameraBounds bounds = GetCameraBounds(cam);

        if (!edgeInitialized)
        {
            SnapToNearestEdge(bounds);
        }

        MoveAlongCurrentEdge(bounds, crawlSpeed * Time.deltaTime);
        AlignToEdge();
    }

    private Camera ResolveCamera()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        return targetCamera;
    }

    private void SnapToNearestEdge()
    {
        Camera cam = ResolveCamera();

        if (cam == null)
        {
            return;
        }

        SnapToNearestEdge(GetCameraBounds(cam));
    }

    private void SnapToNearestEdge(CameraBounds bounds)
    {
        Vector3 position = transform.position;
        float leftDistance = Mathf.Abs(position.x - GetFixedCoordinate(bounds, Edge.Left));
        float rightDistance = Mathf.Abs(position.x - GetFixedCoordinate(bounds, Edge.Right));
        float bottomDistance = Mathf.Abs(position.y - GetFixedCoordinate(bounds, Edge.Bottom));
        float topDistance = Mathf.Abs(position.y - GetFixedCoordinate(bounds, Edge.Top));

        currentEdge = Edge.Bottom;
        float bestDistance = bottomDistance;

        if (rightDistance < bestDistance)
        {
            currentEdge = Edge.Right;
            bestDistance = rightDistance;
        }

        if (topDistance < bestDistance)
        {
            currentEdge = Edge.Top;
            bestDistance = topDistance;
        }

        if (leftDistance < bestDistance)
        {
            currentEdge = Edge.Left;
        }

        transform.position = ClampToEdge(position, bounds, currentEdge);
        edgeInitialized = true;
        AlignToEdge();
    }

    private void MoveAlongCurrentEdge(CameraBounds bounds, float distance)
    {
        if (distance <= 0f)
        {
            return;
        }

        Vector3 position = transform.position;
        float remainingDistance = distance;
        int safetyCounter = 0;

        while (remainingDistance > 0f && safetyCounter < 8)
        {
            safetyCounter++;

            float distanceToCorner = Mathf.Max(GetDistanceToCorner(position, bounds), 0f);

            if (distanceToCorner <= 0.0001f)
            {
                position = ClampToEdge(position, bounds, currentEdge);
                AdvanceEdge();
                continue;
            }

            float step = Mathf.Min(distanceToCorner, remainingDistance);
            Vector2 tangent = GetTangent(currentEdge);

            position += new Vector3(tangent.x, tangent.y, 0f) * step;
            remainingDistance -= step;

            if (step >= distanceToCorner)
            {
                position = ClampToEdge(position, bounds, currentEdge);
                AdvanceEdge();
            }
        }

        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    private float GetDistanceToCorner(Vector3 position, CameraBounds bounds)
    {
        Vector2 tangent = GetTangent(currentEdge);
        Vector2 travelRange = GetTravelRange(bounds, currentEdge);

        switch (currentEdge)
        {
            case Edge.Bottom:
            case Edge.Top:
                return tangent.x >= 0f ? travelRange.y - position.x : position.x - travelRange.x;
            case Edge.Right:
            case Edge.Left:
                return tangent.y >= 0f ? travelRange.y - position.y : position.y - travelRange.x;
            default:
                return 0f;
        }
    }

    private void AdvanceEdge()
    {
        currentEdge = clockwise
            ? currentEdge switch
            {
                Edge.Bottom => Edge.Right,
                Edge.Right => Edge.Top,
                Edge.Top => Edge.Left,
                _ => Edge.Bottom
            }
            : currentEdge switch
            {
                Edge.Bottom => Edge.Left,
                Edge.Left => Edge.Top,
                Edge.Top => Edge.Right,
                _ => Edge.Bottom
            };
    }

    private Vector2 GetTangent(Edge edge)
    {
        Vector2 inwardNormal = GetInwardNormal(edge);
        Vector2 clockwiseTangent = new Vector2(inwardNormal.y, -inwardNormal.x);
        return clockwise ? clockwiseTangent : -clockwiseTangent;
    }

    private static Vector2 GetInwardNormal(Edge edge)
    {
        return edge switch
        {
            Edge.Bottom => Vector2.up,
            Edge.Right => Vector2.left,
            Edge.Top => Vector2.down,
            _ => Vector2.right
        };
    }

    private void AlignToEdge()
    {
        float rotationZ = Mathf.Atan2(GetInwardNormal(currentEdge).y, GetInwardNormal(currentEdge).x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, rotationZ);
    }

    private CameraBounds GetCameraBounds(Camera cam)
    {
        float depth = Mathf.Abs(transform.position.z - cam.transform.position.z);
        Vector3 bottomLeft = cam.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
        Vector3 topRight = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth));

        return new CameraBounds
        {
            Left = Mathf.Min(bottomLeft.x, topRight.x),
            Right = Mathf.Max(bottomLeft.x, topRight.x),
            Bottom = Mathf.Min(bottomLeft.y, topRight.y),
            Top = Mathf.Max(bottomLeft.y, topRight.y)
        };
    }

    private Vector3 ClampToEdge(Vector3 position, CameraBounds bounds, Edge edge)
    {
        Vector2 travelRange = GetTravelRange(bounds, edge);
        float x = position.x;
        float y = position.y;

        switch (edge)
        {
            case Edge.Bottom:
                x = Mathf.Clamp(position.x, travelRange.x, travelRange.y);
                y = GetFixedCoordinate(bounds, edge);
                break;
            case Edge.Right:
                x = GetFixedCoordinate(bounds, edge);
                y = Mathf.Clamp(position.y, travelRange.x, travelRange.y);
                break;
            case Edge.Top:
                x = Mathf.Clamp(position.x, travelRange.x, travelRange.y);
                y = GetFixedCoordinate(bounds, edge);
                break;
            case Edge.Left:
                x = GetFixedCoordinate(bounds, edge);
                y = Mathf.Clamp(position.y, travelRange.x, travelRange.y);
                break;
        }

        return new Vector3(x, y, position.z);
    }

    private Vector2 GetTravelRange(CameraBounds bounds, Edge edge)
    {
        if (edge == Edge.Bottom || edge == Edge.Top)
        {
            float min = bounds.Left + GetSupportDistance(edge, Vector2.left) + edgeInset;
            float max = bounds.Right - GetSupportDistance(edge, Vector2.right) - edgeInset;
            return CreateRange(min, max);
        }

        float verticalMin = bounds.Bottom + GetSupportDistance(edge, Vector2.down) + edgeInset;
        float verticalMax = bounds.Top - GetSupportDistance(edge, Vector2.up) - edgeInset;
        return CreateRange(verticalMin, verticalMax);
    }

    private float GetFixedCoordinate(CameraBounds bounds, Edge edge)
    {
        return edge switch
        {
            Edge.Bottom => bounds.Bottom + GetSupportDistance(edge, Vector2.down) + edgeInset,
            Edge.Right => bounds.Right - GetSupportDistance(edge, Vector2.right) - edgeInset,
            Edge.Top => bounds.Top - GetSupportDistance(edge, Vector2.up) - edgeInset,
            _ => bounds.Left + GetSupportDistance(edge, Vector2.left) + edgeInset
        };
    }

    private Vector2 CreateRange(float min, float max)
    {
        if (min <= max)
        {
            return new Vector2(min, max);
        }

        float center = (min + max) * 0.5f;
        return new Vector2(center, center);
    }

    private float GetSupportDistance(Edge edge, Vector2 direction)
    {
        Quaternion rotation = GetEdgeRotation(edge);
        float bestProjection = 0f;

        for (int i = 0; i < localSupportPoints.Count; i++)
        {
            Vector2 rotatedCorner = rotation * localSupportPoints[i];
            float projection = Vector2.Dot(rotatedCorner, direction);

            if (i == 0 || projection > bestProjection)
            {
                bestProjection = projection;
            }
        }

        return Mathf.Max(0f, bestProjection);
    }

    private Quaternion GetEdgeRotation(Edge edge)
    {
        float rotationZ = Mathf.Atan2(GetInwardNormal(edge).y, GetInwardNormal(edge).x) * Mathf.Rad2Deg - 90f;
        return Quaternion.Euler(0f, 0f, rotationZ);
    }

    private void CacheLocalSupportPoints()
    {
        localSupportPoints.Clear();

        if (wormRenderer == null)
        {
            return;
        }

        Sprite sprite = wormRenderer.sprite;

        if (sprite == null)
        {
            return;
        }

        Vector3 lossyScale = transform.lossyScale;
        int shapeCount = sprite.GetPhysicsShapeCount();

        for (int shapeIndex = 0; shapeIndex < shapeCount; shapeIndex++)
        {
            physicsShapeBuffer.Clear();
            sprite.GetPhysicsShape(shapeIndex, physicsShapeBuffer);

            for (int pointIndex = 0; pointIndex < physicsShapeBuffer.Count; pointIndex++)
            {
                Vector2 point = physicsShapeBuffer[pointIndex];
                localSupportPoints.Add(new Vector2(
                    point.x * lossyScale.x,
                    point.y * lossyScale.y));
            }
        }

        if (localSupportPoints.Count > 0)
        {
            return;
        }

        Bounds localBounds = wormRenderer.localBounds;
        float minX = localBounds.min.x * lossyScale.x;
        float maxX = localBounds.max.x * lossyScale.x;
        float minY = localBounds.min.y * lossyScale.y;
        float maxY = localBounds.max.y * lossyScale.y;

        if (minX > maxX)
        {
            (minX, maxX) = (maxX, minX);
        }

        if (minY > maxY)
        {
            (minY, maxY) = (maxY, minY);
        }

        localSupportPoints.Add(new Vector2(minX, minY));
        localSupportPoints.Add(new Vector2(minX, maxY));
        localSupportPoints.Add(new Vector2(maxX, minY));
        localSupportPoints.Add(new Vector2(maxX, maxY));
    }
}
