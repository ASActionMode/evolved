using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class MeshSeparatorWindow : EditorWindow
{
    private const string OutputFolder = "Assets/SeparatedMeshes";
    private const float PlaneEpsilon = 1e-5f;

    [SerializeField] private GameObject separatingMeshObject;
    [SerializeField] private GameObject boundingObject;

    private string _statusMessage;
    private MessageType _statusType = MessageType.None;

    [MenuItem("Tools/Mesh Separator")]
    public static void ShowWindow()
    {
        var window = GetWindow<MeshSeparatorWindow>("Mesh Separator");
        window.minSize = new Vector2(380f, 170f);
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6f);

        EditorGUI.BeginChangeCheck();
        separatingMeshObject = (GameObject)EditorGUILayout.ObjectField(
            "Separating Mesh",
            separatingMeshObject,
            typeof(GameObject),
            true);

        boundingObject = (GameObject)EditorGUILayout.ObjectField(
            "Bounding Object",
            boundingObject,
            typeof(GameObject),
            true);
        if (EditorGUI.EndChangeCheck())
            SceneView.RepaintAll();

        EditorGUILayout.Space(8f);

        string validationError = ValidateInputs(out MeshFilter targetFilter, out MeshRenderer targetRenderer);
        if (!string.IsNullOrEmpty(validationError))
            EditorGUILayout.HelpBox(validationError, MessageType.Info);

        using (new EditorGUI.DisabledScope(!string.IsNullOrEmpty(validationError)))
        {
            if (GUILayout.Button("Separate Mesh", GUILayout.Height(28f)))
                Separate(targetFilter, targetRenderer);
        }

        if (!string.IsNullOrEmpty(_statusMessage))
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.HelpBox(_statusMessage, _statusType);
        }
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (separatingMeshObject != null)
        {
            var mf = separatingMeshObject.GetComponent<MeshFilter>();
            var mr = separatingMeshObject.GetComponent<MeshRenderer>();
            if (mf != null && mf.sharedMesh != null && mr != null)
            {
                Handles.color = new Color(1f, 0.85f, 0.1f, 0.9f);
                GetStaticBatchInfo(mr, mf.sharedMesh.subMeshCount, out int firstSub, out int subCount, out Transform batchRoot, out bool isBatched);
                if (isBatched)
                {
                    Bounds b = default;
                    bool hasB = false;
                    for (int s = firstSub; s < firstSub + subCount && s < mf.sharedMesh.subMeshCount; s++)
                    {
                        Bounds sb = mf.sharedMesh.GetSubMesh(s).bounds;
                        if (!hasB) { b = sb; hasB = true; }
                        else b.Encapsulate(sb);
                    }
                    if (hasB)
                        DrawLocalBox(batchRoot, b);
                }
                else
                {
                    DrawLocalBox(mf.transform, mf.sharedMesh.bounds);
                }
            }
        }

        if (boundingObject != null)
        {
            LocalBoxBounds box = ResolveBoundingBox(boundingObject);
            if (!box.IsDegenerate)
            {
                Handles.color = new Color(0.1f, 1f, 0.85f, 0.95f);
                DrawLocalBox(box.Transform, box.Bounds);
            }
        }
    }

    private static void DrawLocalBox(Transform tf, Bounds b)
    {
        Vector3 c = b.center;
        Vector3 e = b.extents;
        Vector3 p000 = c + new Vector3(-e.x, -e.y, -e.z);
        Vector3 p100 = c + new Vector3(+e.x, -e.y, -e.z);
        Vector3 p010 = c + new Vector3(-e.x, +e.y, -e.z);
        Vector3 p110 = c + new Vector3(+e.x, +e.y, -e.z);
        Vector3 p001 = c + new Vector3(-e.x, -e.y, +e.z);
        Vector3 p101 = c + new Vector3(+e.x, -e.y, +e.z);
        Vector3 p011 = c + new Vector3(-e.x, +e.y, +e.z);
        Vector3 p111 = c + new Vector3(+e.x, +e.y, +e.z);

        if (tf != null)
        {
            p000 = tf.TransformPoint(p000);
            p100 = tf.TransformPoint(p100);
            p010 = tf.TransformPoint(p010);
            p110 = tf.TransformPoint(p110);
            p001 = tf.TransformPoint(p001);
            p101 = tf.TransformPoint(p101);
            p011 = tf.TransformPoint(p011);
            p111 = tf.TransformPoint(p111);
        }

        Handles.DrawLine(p000, p100); Handles.DrawLine(p100, p110); Handles.DrawLine(p110, p010); Handles.DrawLine(p010, p000);
        Handles.DrawLine(p001, p101); Handles.DrawLine(p101, p111); Handles.DrawLine(p111, p011); Handles.DrawLine(p011, p001);
        Handles.DrawLine(p000, p001); Handles.DrawLine(p100, p101); Handles.DrawLine(p110, p111); Handles.DrawLine(p010, p011);
    }

    private string ValidateInputs(out MeshFilter targetFilter, out MeshRenderer targetRenderer)
    {
        targetFilter = null;
        targetRenderer = null;

        if (separatingMeshObject == null)
            return "Assign a GameObject to Separating Mesh.";

        if (boundingObject == null)
            return "Assign a GameObject to Bounding Object.";

        if (separatingMeshObject == boundingObject)
            return "Separating Mesh and Bounding Object must be different GameObjects.";

        targetFilter = separatingMeshObject.GetComponent<MeshFilter>();
        targetRenderer = separatingMeshObject.GetComponent<MeshRenderer>();

        if (targetFilter == null || targetFilter.sharedMesh == null)
            return "Separating Mesh must have a MeshFilter with an assigned Mesh.";

        if (targetRenderer == null)
            return "Separating Mesh must have a MeshRenderer.";

        return null;
    }

    private static void GetStaticBatchInfo(
        MeshRenderer renderer,
        int meshSubMeshCount,
        out int firstSubMesh,
        out int subMeshCount,
        out Transform batchRoot,
        out bool isStaticBatched)
    {
        var so = new SerializedObject(renderer);
        firstSubMesh = so.FindProperty("m_StaticBatchInfo.firstSubMesh")?.intValue ?? 0;
        subMeshCount = so.FindProperty("m_StaticBatchInfo.subMeshCount")?.intValue ?? 0;
        batchRoot = so.FindProperty("m_StaticBatchRoot")?.objectReferenceValue as Transform;
        isStaticBatched = subMeshCount > 0;

        if (!isStaticBatched)
        {
            firstSubMesh = 0;
            subMeshCount = meshSubMeshCount;
        }
        else
        {
            firstSubMesh = Mathf.Clamp(firstSubMesh, 0, Mathf.Max(0, meshSubMeshCount - 1));
            subMeshCount = Mathf.Clamp(subMeshCount, 0, meshSubMeshCount - firstSubMesh);
        }
    }

    private void Separate(MeshFilter targetFilter, MeshRenderer targetRenderer)
    {
        Mesh srcMesh = targetFilter.sharedMesh;
        Vector3[] rawVerts = srcMesh.vertices;
        if (rawVerts == null || rawVerts.Length == 0 || srcMesh.subMeshCount == 0)
        {
            SetStatus("Source mesh contains no readable geometry.", MessageType.Warning);
            return;
        }

        LocalBoxBounds boundsBox = ResolveBoundingBox(boundingObject);
        if (boundsBox.IsDegenerate)
        {
            SetStatus("Bounding Object has zero scale or empty bounds.", MessageType.Warning);
            return;
        }

        GetStaticBatchInfo(targetRenderer, srcMesh.subMeshCount, out int firstSubMesh, out int activeSubMeshCount, out Transform batchRoot, out bool isStaticBatched);
        if (activeSubMeshCount == 0)
        {
            SetStatus("Separating Mesh has no active submeshes.", MessageType.Warning);
            return;
        }

        Transform targetTransform = targetFilter.transform;

        // For static-batched meshes, Combined Mesh vertices live in batchRoot/world space, NOT targetTransform local space.
        // Normalize vertices/normals/tangents into targetTransform local space so outputs work cleanly once unbatched.
        SourceMeshData srcData = SourceMeshData.Extract(srcMesh, isStaticBatched ? batchRoot : targetTransform, targetTransform, isStaticBatched);

        var insideBuilder = new OutputMeshBuilder(srcData);
        var outsideBuilder = new OutputMeshBuilder(srcData);

        var insideTris = new List<int>[activeSubMeshCount];
        var outsideTris = new List<int>[activeSubMeshCount];
        int totalInsideTris = 0;
        int totalOutsideTris = 0;
        Bounds meshBoxSpaceBounds = default;
        bool hasBoundsSample = false;

        for (int localSub = 0; localSub < activeSubMeshCount; localSub++)
        {
            int srcSub = firstSubMesh + localSub;
            insideTris[localSub] = new List<int>();
            outsideTris[localSub] = new List<int>();

            int[] tris = srcMesh.GetTriangles(srcSub);
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                int i0 = tris[i];
                int i1 = tris[i + 1];
                int i2 = tris[i + 2];

                Vector3 b0 = boundsBox.WorldToBox(targetTransform.TransformPoint(srcData.Vertices[i0]));
                Vector3 b1 = boundsBox.WorldToBox(targetTransform.TransformPoint(srcData.Vertices[i1]));
                Vector3 b2 = boundsBox.WorldToBox(targetTransform.TransformPoint(srcData.Vertices[i2]));

                if (!hasBoundsSample)
                {
                    meshBoxSpaceBounds = new Bounds(b0, Vector3.zero);
                    hasBoundsSample = true;
                }
                else
                {
                    meshBoxSpaceBounds.Encapsulate(b0);
                }
                meshBoxSpaceBounds.Encapsulate(b1);
                meshBoxSpaceBounds.Encapsulate(b2);

                if (!boundsBox.MayOverlapTriangle(b0, b1, b2))
                {
                    AddOriginalTri(outsideBuilder, outsideTris[localSub], i0, i1, i2);
                    totalOutsideTris++;
                    continue;
                }

                if (boundsBox.ContainsPoint(b0) && boundsBox.ContainsPoint(b1) && boundsBox.ContainsPoint(b2))
                {
                    AddOriginalTri(insideBuilder, insideTris[localSub], i0, i1, i2);
                    totalInsideTris++;
                    continue;
                }

                ClipResult clip = ClipTriangleToBox(srcData, i0, i1, i2, b0, b1, b2, boundsBox.Bounds);
                if (!clip.HasInside)
                {
                    AddOriginalTri(outsideBuilder, outsideTris[localSub], i0, i1, i2);
                    totalOutsideTris++;
                }
                else
                {
                    for (int t = 0; t + 2 < clip.InsideVerts.Count; t += 3)
                    {
                        insideTris[localSub].Add(insideBuilder.AddClippedVertex(clip.InsideVerts[t]));
                        insideTris[localSub].Add(insideBuilder.AddClippedVertex(clip.InsideVerts[t + 1]));
                        insideTris[localSub].Add(insideBuilder.AddClippedVertex(clip.InsideVerts[t + 2]));
                        totalInsideTris++;
                    }

                    for (int t = 0; t + 2 < clip.OutsideVerts.Count; t += 3)
                    {
                        outsideTris[localSub].Add(outsideBuilder.AddClippedVertex(clip.OutsideVerts[t]));
                        outsideTris[localSub].Add(outsideBuilder.AddClippedVertex(clip.OutsideVerts[t + 1]));
                        outsideTris[localSub].Add(outsideBuilder.AddClippedVertex(clip.OutsideVerts[t + 2]));
                        totalOutsideTris++;
                    }
                }
            }
        }

        if (totalInsideTris == 0)
        {
            SetStatus(
                $"No geometry overlapped Bounding Object ({boundsBox.Source}).\n" +
                $"SubMesh range={firstSubMesh}..{firstSubMesh + activeSubMeshCount - 1} (staticBatched={isStaticBatched})\n" +
                $"Mesh in box-space: center={meshBoxSpaceBounds.center}, size={meshBoxSpaceBounds.size}\n" +
                $"Bounding box-space: center={boundsBox.Bounds.center}, size={boundsBox.Bounds.size}",
                MessageType.Warning);
            return;
        }

        Material[] srcMaterials = targetRenderer.sharedMaterials;
        string meshLabel = SanitizeFileName(separatingMeshObject.name);
        Mesh separatedMesh = insideBuilder.ToMesh(insideTris, srcMaterials, $"{meshLabel}_Separated", out Material[] separatedMaterials);
        Mesh remainingMesh = outsideBuilder.ToMesh(outsideTris, srcMaterials, $"{meshLabel}_Remaining", out Material[] remainingMaterials);

        EnsureOutputFolderExists();
        string separatedAssetPath = AssetDatabase.GenerateUniqueAssetPath($"{OutputFolder}/{meshLabel}_Separated.asset");
        string remainingAssetPath = AssetDatabase.GenerateUniqueAssetPath($"{OutputFolder}/{meshLabel}_Remaining.asset");

        AssetDatabase.CreateAsset(separatedMesh, separatedAssetPath);
        AssetDatabase.CreateAsset(remainingMesh, remainingAssetPath);
        AssetDatabase.SaveAssets();

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Separate Mesh");

        var separatedGo = new GameObject($"{separatingMeshObject.name}_Separated");
        Undo.RegisterCreatedObjectUndo(separatedGo, "Create Separated Mesh Object");
        separatedGo.transform.SetParent(targetTransform.parent, false);
        separatedGo.transform.SetSiblingIndex(targetTransform.GetSiblingIndex() + 1);
        separatedGo.transform.localPosition = targetTransform.localPosition;
        separatedGo.transform.localRotation = targetTransform.localRotation;
        separatedGo.transform.localScale = targetTransform.localScale;
        separatedGo.layer = separatingMeshObject.layer;
        separatedGo.tag = separatingMeshObject.tag;
        GameObjectUtility.SetStaticEditorFlags(separatedGo, GameObjectUtility.GetStaticEditorFlags(separatingMeshObject));

        MeshFilter sepFilter = separatedGo.AddComponent<MeshFilter>();
        sepFilter.sharedMesh = separatedMesh;

        MeshRenderer sepRenderer = separatedGo.AddComponent<MeshRenderer>();
        CopyRendererSettings(targetRenderer, sepRenderer);
        sepRenderer.sharedMaterials = separatedMaterials;

        Undo.RecordObject(targetFilter, "Update Remaining Mesh");
        Undo.RecordObject(targetRenderer, "Update Remaining Materials");
        targetFilter.sharedMesh = remainingMesh;
        targetRenderer.sharedMaterials = remainingMaterials;

        if (isStaticBatched)
        {
            var rSo = new SerializedObject(targetRenderer);
            SerializedProperty firstProp = rSo.FindProperty("m_StaticBatchInfo.firstSubMesh");
            SerializedProperty countProp = rSo.FindProperty("m_StaticBatchInfo.subMeshCount");
            SerializedProperty rootProp = rSo.FindProperty("m_StaticBatchRoot");
            if (firstProp != null) firstProp.intValue = 0;
            if (countProp != null) countProp.intValue = 0;
            if (rootProp != null) rootProp.objectReferenceValue = null;
            rSo.ApplyModifiedPropertiesWithoutUndo();
        }

        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = separatedGo;
        SceneView.RepaintAll();

        SetStatus(
            $"Separated {totalInsideTris} triangles into '{separatedGo.name}' ({totalOutsideTris} triangles remaining on '{separatingMeshObject.name}').",
            MessageType.Info);
    }

    private static void AddOriginalTri(OutputMeshBuilder builder, List<int> triList, int i0, int i1, int i2)
    {
        triList.Add(builder.AddSourceVertex(i0));
        triList.Add(builder.AddSourceVertex(i1));
        triList.Add(builder.AddSourceVertex(i2));
    }

    private static ClipResult ClipTriangleToBox(
        SourceMeshData src,
        int i0, int i1, int i2,
        Vector3 b0, Vector3 b1, Vector3 b2,
        Bounds box)
    {
        var current = new List<ClipVertex>(8)
        {
            src.MakeClipVertex(i0, b0),
            src.MakeClipVertex(i1, b1),
            src.MakeClipVertex(i2, b2)
        };

        var outsideTris = new List<ClipVertex>();
        Vector3 min = box.min;
        Vector3 max = box.max;

        for (int axis = 0; axis < 3; axis++)
        {
            for (int side = 0; side < 2; side++)
            {
                bool isMinPlane = side == 0;
                float planeVal = isMinPlane ? min[axis] : max[axis];

                SplitPolygonByPlane(current, axis, planeVal, isMinPlane, out List<ClipVertex> inPoly, out List<ClipVertex> outPoly);
                TriangulatePolygon(outPoly, outsideTris);

                if (inPoly.Count < 3)
                    return new ClipResult(false, null, null);

                current = inPoly;
            }
        }

        var insideTris = new List<ClipVertex>();
        TriangulatePolygon(current, insideTris);
        if (insideTris.Count == 0)
            return new ClipResult(false, null, null);

        return new ClipResult(true, insideTris, outsideTris);
    }

    private static void SplitPolygonByPlane(
        List<ClipVertex> poly,
        int axis,
        float planeVal,
        bool isMinPlane,
        out List<ClipVertex> inPoly,
        out List<ClipVertex> outPoly)
    {
        inPoly = new List<ClipVertex>(poly.Count + 2);
        outPoly = new List<ClipVertex>(poly.Count + 2);

        int count = poly.Count;
        if (count < 3) return;

        for (int i = 0; i < count; i++)
        {
            ClipVertex a = poly[i];
            ClipVertex b = poly[(i + 1) % count];

            float da = SignedDistInside(a.BoxPos[axis], planeVal, isMinPlane);
            float db = SignedDistInside(b.BoxPos[axis], planeVal, isMinPlane);
            bool aIn = da >= -PlaneEpsilon;
            bool bIn = db >= -PlaneEpsilon;

            if (aIn && bIn)
            {
                AddDistinct(inPoly, b);
                if (da <= PlaneEpsilon && db <= PlaneEpsilon)
                    AddDistinct(outPoly, b);
            }
            else if (!aIn && !bIn)
            {
                AddDistinct(outPoly, b);
            }
            else if (aIn)
            {
                float denom = da - db;
                float t = Mathf.Abs(denom) > 1e-8f ? Mathf.Clamp01(da / denom) : 0f;
                ClipVertex mid = ClipVertex.Lerp(a, b, t);
                AddDistinct(inPoly, mid);
                AddDistinct(outPoly, mid);
                AddDistinct(outPoly, b);
            }
            else
            {
                float denom = da - db;
                float t = Mathf.Abs(denom) > 1e-8f ? Mathf.Clamp01(da / denom) : 0f;
                ClipVertex mid = ClipVertex.Lerp(a, b, t);
                AddDistinct(inPoly, mid);
                AddDistinct(inPoly, b);
                AddDistinct(outPoly, mid);
            }
        }

        TrimLoopEndpoint(inPoly);
        TrimLoopEndpoint(outPoly);
    }

    private static float SignedDistInside(float coord, float planeVal, bool isMinPlane)
    {
        return isMinPlane ? (coord - planeVal) : (planeVal - coord);
    }

    private static void AddDistinct(List<ClipVertex> list, ClipVertex v)
    {
        if (list.Count > 0 && (list[list.Count - 1].BoxPos - v.BoxPos).sqrMagnitude < 1e-12f)
            return;
        list.Add(v);
    }

    private static void TrimLoopEndpoint(List<ClipVertex> list)
    {
        if (list.Count > 1 && (list[0].BoxPos - list[list.Count - 1].BoxPos).sqrMagnitude < 1e-12f)
            list.RemoveAt(list.Count - 1);
    }

    private static void TriangulatePolygon(List<ClipVertex> poly, List<ClipVertex> triOut)
    {
        if (poly == null || poly.Count < 3)
            return;

        ClipVertex v0 = poly[0];
        for (int i = 1; i + 1 < poly.Count; i++)
        {
            ClipVertex v1 = poly[i];
            ClipVertex v2 = poly[i + 1];
            Vector3 cross = Vector3.Cross(v1.BoxPos - v0.BoxPos, v2.BoxPos - v0.BoxPos);
            if (cross.sqrMagnitude < 1e-14f)
                continue;

            triOut.Add(v0);
            triOut.Add(v1);
            triOut.Add(v2);
        }
    }

    private static LocalBoxBounds ResolveBoundingBox(GameObject boundsGo)
    {
        Transform tf = boundsGo.transform;
        Vector3 lossy = tf.lossyScale;
        if (Mathf.Abs(lossy.x) < 1e-6f || Mathf.Abs(lossy.y) < 1e-6f || Mathf.Abs(lossy.z) < 1e-6f)
            return LocalBoxBounds.Degenerate;

        var boxCollider = boundsGo.GetComponent<BoxCollider>();
        var meshFilter = boundsGo.GetComponent<MeshFilter>();
        bool hasMeshFilter = meshFilter != null && meshFilter.sharedMesh != null;

        if (boxCollider != null && boxCollider.enabled && HasVolume(boxCollider.size))
        {
            bool isCustomCollider = boxCollider.center != Vector3.zero || AbsVec(boxCollider.size) != Vector3.one;
            if (!hasMeshFilter || isCustomCollider)
                return new LocalBoxBounds(tf, new Bounds(boxCollider.center, AbsVec(boxCollider.size)), true, "BoxCollider");
        }

        if (hasMeshFilter)
            return new LocalBoxBounds(tf, PadThinAxes(meshFilter.sharedMesh.bounds), true, "MeshFilter");

        Bounds localCombined = default;
        bool hasAny = false;

        MeshFilter[] childFilters = boundsGo.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < childFilters.Length; i++)
        {
            MeshFilter cf = childFilters[i];
            if (cf == null || cf.sharedMesh == null) continue;
            EncapsulateTransformedBounds(tf, cf.transform, cf.sharedMesh.bounds, ref localCombined, ref hasAny);
        }

        if (hasAny)
            return new LocalBoxBounds(tf, PadThinAxes(localCombined), true, "ChildMeshFilters");

        BoxCollider[] childBoxes = boundsGo.GetComponentsInChildren<BoxCollider>(true);
        for (int i = 0; i < childBoxes.Length; i++)
        {
            BoxCollider cb = childBoxes[i];
            if (cb == null || !HasVolume(cb.size)) continue;
            EncapsulateTransformedBounds(tf, cb.transform, new Bounds(cb.center, AbsVec(cb.size)), ref localCombined, ref hasAny);
        }

        if (hasAny)
            return new LocalBoxBounds(tf, PadThinAxes(localCombined), true, "ChildBoxColliders");

        Renderer[] renderers = boundsGo.GetComponentsInChildren<Renderer>(false);
        if (renderers.Length > 0)
        {
            Bounds worldCombined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                worldCombined.Encapsulate(renderers[i].bounds);
            return new LocalBoxBounds(null, PadThinAxes(worldCombined), false, "WorldRendererBounds");
        }

        Collider[] colliders = boundsGo.GetComponentsInChildren<Collider>(false);
        if (colliders.Length > 0)
        {
            Bounds worldCombined = colliders[0].bounds;
            for (int i = 1; i < colliders.Length; i++)
                worldCombined.Encapsulate(colliders[i].bounds);
            return new LocalBoxBounds(null, PadThinAxes(worldCombined), false, "WorldColliderBounds");
        }

        return new LocalBoxBounds(tf, new Bounds(Vector3.zero, Vector3.one), true, "FallbackUnitBox");
    }

    private static Vector3 AbsVec(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    private static bool HasVolume(Vector3 size)
    {
        return Mathf.Abs(size.x) > 1e-5f && Mathf.Abs(size.y) > 1e-5f && Mathf.Abs(size.z) > 1e-5f;
    }

    private static Bounds PadThinAxes(Bounds b)
    {
        Vector3 size = AbsVec(b.size);
        if (size.x < 0.01f) size.x = 0.01f;
        if (size.y < 0.01f) size.y = 0.01f;
        if (size.z < 0.01f) size.z = 0.01f;
        b.size = size;
        return b;
    }

    private static void EncapsulateTransformedBounds(
        Transform dstLocal,
        Transform srcLocal,
        Bounds srcBounds,
        ref Bounds dstCombined,
        ref bool hasAny)
    {
        Vector3 c = srcBounds.center;
        Vector3 e = AbsVec(srcBounds.extents);
        for (int sx = -1; sx <= 1; sx += 2)
        for (int sy = -1; sy <= 1; sy += 2)
        for (int sz = -1; sz <= 1; sz += 2)
        {
            Vector3 corner = srcLocal.TransformPoint(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
            Vector3 p = dstLocal.InverseTransformPoint(corner);
            if (!hasAny)
            {
                dstCombined = new Bounds(p, Vector3.zero);
                hasAny = true;
            }
            else
            {
                dstCombined.Encapsulate(p);
            }
        }
    }

    private static void CopyRendererSettings(MeshRenderer src, MeshRenderer dst)
    {
        dst.shadowCastingMode = src.shadowCastingMode;
        dst.receiveShadows = src.receiveShadows;
        dst.lightProbeUsage = src.lightProbeUsage;
        dst.reflectionProbeUsage = src.reflectionProbeUsage;
        dst.probeAnchor = src.probeAnchor;
        dst.motionVectorGenerationMode = src.motionVectorGenerationMode;
        dst.allowOcclusionWhenDynamic = src.allowOcclusionWhenDynamic;
        dst.renderingLayerMask = src.renderingLayerMask;
        dst.receiveGI = src.receiveGI;
    }

    private static void EnsureOutputFolderExists()
    {
        if (AssetDatabase.IsValidFolder(OutputFolder))
            return;

        string parent = Path.GetDirectoryName(OutputFolder)?.Replace('\\', '/');
        string folderName = Path.GetFileName(OutputFolder);
        if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
            AssetDatabase.CreateFolder(parent, folderName);
    }

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return string.IsNullOrWhiteSpace(name) ? "Mesh" : name;
    }

    private void SetStatus(string message, MessageType type)
    {
        _statusMessage = message;
        _statusType = type;
        Debug.Log($"[MeshSeparator] {message}");
    }

    private readonly struct LocalBoxBounds
    {
        public static readonly LocalBoxBounds Degenerate = new LocalBoxBounds(null, default, false, "Degenerate", isDegenerate: true);

        public readonly Bounds Bounds;
        public readonly Transform Transform;
        public readonly string Source;
        public readonly bool IsDegenerate;
        private readonly bool _useLocal;

        public LocalBoxBounds(Transform transform, Bounds bounds, bool useLocalTransform, string source, bool isDegenerate = false)
        {
            Transform = transform;
            Bounds = bounds;
            _useLocal = useLocalTransform;
            Source = source;
            IsDegenerate = isDegenerate;
        }

        public Vector3 WorldToBox(Vector3 worldPos)
        {
            return (_useLocal && Transform != null) ? Transform.InverseTransformPoint(worldPos) : worldPos;
        }

        public bool ContainsPoint(Vector3 boxPoint)
        {
            Vector3 min = Bounds.min;
            Vector3 max = Bounds.max;
            return boxPoint.x >= min.x - PlaneEpsilon && boxPoint.x <= max.x + PlaneEpsilon &&
                   boxPoint.y >= min.y - PlaneEpsilon && boxPoint.y <= max.y + PlaneEpsilon &&
                   boxPoint.z >= min.z - PlaneEpsilon && boxPoint.z <= max.z + PlaneEpsilon;
        }

        public bool MayOverlapTriangle(Vector3 p0, Vector3 p1, Vector3 p2)
        {
            Vector3 tMin = Vector3.Min(p0, Vector3.Min(p1, p2));
            Vector3 tMax = Vector3.Max(p0, Vector3.Max(p1, p2));
            Vector3 bMin = Bounds.min;
            Vector3 bMax = Bounds.max;
            return tMax.x >= bMin.x - PlaneEpsilon && tMin.x <= bMax.x + PlaneEpsilon &&
                   tMax.y >= bMin.y - PlaneEpsilon && tMin.y <= bMax.y + PlaneEpsilon &&
                   tMax.z >= bMin.z - PlaneEpsilon && tMin.z <= bMax.z + PlaneEpsilon;
        }
    }

    private sealed class SourceMeshData
    {
        public Vector3[] Vertices;
        public Vector3[] Normals;
        public Vector4[] Tangents;
        public Color32[] Colors;
        public bool HasNormals;
        public bool HasTangents;
        public bool HasColors;
        public readonly int[] UvDims = new int[8];
        public readonly List<Vector4>[] Uvs = new List<Vector4>[8];
        public IndexFormat SourceIndexFormat;

        public static SourceMeshData Extract(Mesh mesh, Transform sourceSpace, Transform targetLocalSpace, bool remapToTargetLocal)
        {
            Vector3[] rawVerts = mesh.vertices;
            int vc = rawVerts.Length;
            var verts = new Vector3[vc];
            if (remapToTargetLocal)
            {
                for (int i = 0; i < vc; i++)
                {
                    Vector3 worldPos = sourceSpace != null ? sourceSpace.TransformPoint(rawVerts[i]) : rawVerts[i];
                    verts[i] = targetLocalSpace.InverseTransformPoint(worldPos);
                }
            }
            else
            {
                Array.Copy(rawVerts, verts, vc);
            }

            var data = new SourceMeshData
            {
                Vertices = verts,
                SourceIndexFormat = mesh.indexFormat
            };

            Vector3[] rawNormals = mesh.normals;
            if (rawNormals != null && rawNormals.Length == vc)
            {
                if (remapToTargetLocal)
                {
                    var norm = new Vector3[vc];
                    Matrix4x4 srcInvT = sourceSpace != null ? sourceSpace.worldToLocalMatrix.transpose : Matrix4x4.identity;
                    Matrix4x4 dstT = targetLocalSpace.localToWorldMatrix.transpose;
                    for (int i = 0; i < vc; i++)
                    {
                        Vector3 wn = sourceSpace != null ? srcInvT.MultiplyVector(rawNormals[i]) : rawNormals[i];
                        Vector3 ln = dstT.MultiplyVector(wn);
                        norm[i] = ln.sqrMagnitude > 1e-12f ? ln.normalized : Vector3.up;
                    }
                    data.Normals = norm;
                }
                else
                {
                    data.Normals = rawNormals;
                }
                data.HasNormals = true;
            }

            Vector4[] rawTangents = mesh.tangents;
            if (rawTangents != null && rawTangents.Length == vc)
            {
                if (remapToTargetLocal)
                {
                    var tang = new Vector4[vc];
                    for (int i = 0; i < vc; i++)
                    {
                        Vector3 txyz = new Vector3(rawTangents[i].x, rawTangents[i].y, rawTangents[i].z);
                        Vector3 wt = sourceSpace != null ? sourceSpace.TransformDirection(txyz) : txyz;
                        Vector3 lt = targetLocalSpace.InverseTransformDirection(wt);
                        if (lt.sqrMagnitude > 1e-8f) lt.Normalize();
                        tang[i] = new Vector4(lt.x, lt.y, lt.z, rawTangents[i].w);
                    }
                    data.Tangents = tang;
                }
                else
                {
                    data.Tangents = rawTangents;
                }
                data.HasTangents = true;
            }

            Color32[] c = mesh.colors32;
            if (c != null && c.Length == vc) { data.Colors = c; data.HasColors = true; }

            for (int ch = 0; ch < 8; ch++)
            {
                VertexAttribute attr = VertexAttribute.TexCoord0 + ch;
                if (!mesh.HasVertexAttribute(attr)) continue;

                var list = new List<Vector4>(vc);
                mesh.GetUVs(ch, list);
                if (list.Count == vc)
                {
                    data.UvDims[ch] = mesh.GetVertexAttributeDimension(attr);
                    data.Uvs[ch] = list;
                }
            }

            return data;
        }

        public ClipVertex MakeClipVertex(int index, Vector3 boxPos)
        {
            var uvVals = new Vector4[8];
            for (int ch = 0; ch < 8; ch++)
            {
                if (Uvs[ch] != null)
                    uvVals[ch] = Uvs[ch][index];
            }

            return new ClipVertex(
                Vertices[index],
                boxPos,
                HasNormals ? Normals[index] : Vector3.up,
                HasTangents ? Tangents[index] : new Vector4(1f, 0f, 0f, 1f),
                HasColors ? Colors[index] : new Color32(255, 255, 255, 255),
                uvVals);
        }
    }

    private readonly struct ClipVertex
    {
        public readonly Vector3 LocalPos;
        public readonly Vector3 BoxPos;
        public readonly Vector3 Normal;
        public readonly Vector4 Tangent;
        public readonly Color32 Color;
        public readonly Vector4[] Uvs;

        public ClipVertex(Vector3 localPos, Vector3 boxPos, Vector3 normal, Vector4 tangent, Color32 color, Vector4[] uvs)
        {
            LocalPos = localPos;
            BoxPos = boxPos;
            Normal = normal;
            Tangent = tangent;
            Color = color;
            Uvs = uvs;
        }

        public static ClipVertex Lerp(ClipVertex a, ClipVertex b, float t)
        {
            Vector3 n = Vector3.Lerp(a.Normal, b.Normal, t);
            if (n.sqrMagnitude > 1e-8f) n.Normalize();

            Vector3 txyz = Vector3.Lerp(
                new Vector3(a.Tangent.x, a.Tangent.y, a.Tangent.z),
                new Vector3(b.Tangent.x, b.Tangent.y, b.Tangent.z),
                t);
            if (txyz.sqrMagnitude > 1e-8f) txyz.Normalize();

            var uvs = new Vector4[8];
            for (int ch = 0; ch < 8; ch++)
                uvs[ch] = Vector4.Lerp(a.Uvs[ch], b.Uvs[ch], t);

            return new ClipVertex(
                Vector3.Lerp(a.LocalPos, b.LocalPos, t),
                Vector3.Lerp(a.BoxPos, b.BoxPos, t),
                n,
                new Vector4(txyz.x, txyz.y, txyz.z, a.Tangent.w),
                Color32.Lerp(a.Color, b.Color, t),
                uvs);
        }
    }

    private readonly struct ClipResult
    {
        public readonly bool HasInside;
        public readonly List<ClipVertex> InsideVerts;
        public readonly List<ClipVertex> OutsideVerts;

        public ClipResult(bool hasInside, List<ClipVertex> insideVerts, List<ClipVertex> outsideVerts)
        {
            HasInside = hasInside;
            InsideVerts = insideVerts;
            OutsideVerts = outsideVerts;
        }
    }

    private sealed class OutputMeshBuilder
    {
        private readonly SourceMeshData _src;
        private readonly Dictionary<int, int> _srcToDst = new Dictionary<int, int>();
        private readonly List<Vector3> _verts = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector4> _tangents = new List<Vector4>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<Vector4>[] _uvs = new List<Vector4>[8];

        public OutputMeshBuilder(SourceMeshData src)
        {
            _src = src;
            for (int ch = 0; ch < 8; ch++)
            {
                if (_src.Uvs[ch] != null)
                    _uvs[ch] = new List<Vector4>();
            }
        }

        public int AddSourceVertex(int srcIdx)
        {
            if (_srcToDst.TryGetValue(srcIdx, out int existing))
                return existing;

            int idx = _verts.Count;
            _srcToDst.Add(srcIdx, idx);

            _verts.Add(_src.Vertices[srcIdx]);
            if (_src.HasNormals) _normals.Add(_src.Normals[srcIdx]);
            if (_src.HasTangents) _tangents.Add(_src.Tangents[srcIdx]);
            if (_src.HasColors) _colors.Add(_src.Colors[srcIdx]);
            for (int ch = 0; ch < 8; ch++)
            {
                if (_uvs[ch] != null)
                    _uvs[ch].Add(_src.Uvs[ch][srcIdx]);
            }

            return idx;
        }

        public int AddClippedVertex(ClipVertex v)
        {
            int idx = _verts.Count;
            _verts.Add(v.LocalPos);
            if (_src.HasNormals) _normals.Add(v.Normal);
            if (_src.HasTangents) _tangents.Add(v.Tangent);
            if (_src.HasColors) _colors.Add(v.Color);
            for (int ch = 0; ch < 8; ch++)
            {
                if (_uvs[ch] != null)
                    _uvs[ch].Add(v.Uvs[ch]);
            }

            return idx;
        }

        public Mesh ToMesh(
            List<int>[] submeshTris,
            Material[] srcMaterials,
            string meshName,
            out Material[] filteredMaterials)
        {
            var keptSubs = new List<int[]>();
            var keptMats = new List<Material>();
            for (int s = 0; s < submeshTris.Length; s++)
            {
                if (submeshTris[s].Count == 0)
                    continue;

                keptSubs.Add(submeshTris[s].ToArray());
                Material mat = (srcMaterials != null && s < srcMaterials.Length) ? srcMaterials[s] : null;
                keptMats.Add(mat);
            }

            filteredMaterials = keptMats.ToArray();

            var dst = new Mesh
            {
                name = meshName,
                indexFormat = _verts.Count > 65535 ? IndexFormat.UInt32 : _src.SourceIndexFormat
            };

            if (_verts.Count == 0)
                return dst;

            dst.SetVertices(_verts);
            if (_src.HasNormals) dst.SetNormals(_normals);
            if (_src.HasTangents) dst.SetTangents(_tangents);
            if (_src.HasColors) dst.SetColors(_colors);

            for (int ch = 0; ch < 8; ch++)
            {
                if (_uvs[ch] == null) continue;

                int dim = _src.UvDims[ch];
                if (dim <= 2)
                {
                    var uv2 = new List<Vector2>(_uvs[ch].Count);
                    for (int i = 0; i < _uvs[ch].Count; i++)
                        uv2.Add(new Vector2(_uvs[ch][i].x, _uvs[ch][i].y));
                    dst.SetUVs(ch, uv2);
                }
                else if (dim == 3)
                {
                    var uv3 = new List<Vector3>(_uvs[ch].Count);
                    for (int i = 0; i < _uvs[ch].Count; i++)
                        uv3.Add(new Vector3(_uvs[ch][i].x, _uvs[ch][i].y, _uvs[ch][i].z));
                    dst.SetUVs(ch, uv3);
                }
                else
                {
                    dst.SetUVs(ch, _uvs[ch]);
                }
            }

            dst.subMeshCount = keptSubs.Count;
            for (int s = 0; s < keptSubs.Count; s++)
                dst.SetTriangles(keptSubs[s], s, calculateBounds: false);

            dst.RecalculateBounds();
            return dst;
        }
    }
}
