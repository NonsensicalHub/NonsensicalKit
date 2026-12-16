#if CINE_SPLINES
using System.Collections.Generic;
using CineShot.Core;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Splines;
using UnityEngine;
using UnityEngine.Splines;

namespace CineShot.Editor
{
    /// <summary>
    /// 有 com.unity.splines 时：用公开的 SplineHandles.DoSpline 画曲线，用 BezierKnot 编点，再烘焙回 CineSpline。
    /// Splines 2.1 的 SplineInfo / SelectableKnot 是 Unity.Splines.Editor 的 internal，且没有 DoHandles。
    /// 隐藏 SplineContainer 不进场景、不进播放。
    /// </summary>
    [InitializeOnLoad]
    static class CineUnitySplineEditor
    {
        class Session
        {
            public GameObject Go;
            public SplineContainer Container;
            public int AssetStamp;
        }

        static readonly Dictionary<int, Session> s_Sessions = new Dictionary<int, Session>();
        static Session s_Active;
        static bool s_Dirty;

        static CineUnitySplineEditor()
        {
            Spline.Changed += OnSplineChanged;
            AssemblyReloadEvents.beforeAssemblyReload += DisposeAll;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
                DisposeAll();
        }

        static void OnSplineChanged(Spline spline, int knotIndex, SplineModification modification)
        {
            if (s_Active == null || s_Active.Container == null)
                return;
            if (spline == s_Active.Container.Spline)
                s_Dirty = true;
        }

        public static bool TryDraw(CineSpline cine, bool editPoints)
        {
            if (cine == null || cine.knots == null || cine.knots.Length == 0)
                return true;

            Session session = Bind(cine);
            if (session == null || session.Container == null || session.Container.Spline == null)
                return false;

            s_Active = session;
            s_Dirty = false;

            SplineHandles.DoSpline(session.Container.Spline);
            if (!editPoints)
            {
                s_Active = null;
                return true;
            }

            bool changed = s_Dirty;
            if (DrawKnotHandles(cine, session))
                changed = true;
            s_Active = null;
            if (changed)
                Bake(cine, session, true);
            return true;
        }

        static bool DrawKnotHandles(CineSpline cine, Session session)
        {
            Spline spline = session.Container.Spline;
            Transform tr = session.Container.transform;
            if (spline == null || tr == null || spline.Count == 0)
                return false;

            bool changed = false;
            for (int i = 0; i < spline.Count; i++)
            {
                BezierKnot knot = spline[i];
                Vector3 world = tr.TransformPoint(ToVector3(knot.Position));
                float size = HandleUtility.GetHandleSize(world) * (i == CineSplineEditor.s_SelectedPoint ? 0.10f : 0.08f);
                int id = GUIUtility.GetControlID(FocusType.Passive);
                EditorGUI.BeginChangeCheck();
                Vector3 moved = FreeMove(id, world, size, Handles.SphereHandleCap);
                if (GUIUtility.hotControl == id)
                    CineSplineEditor.s_SelectedPoint = i;
                if (!EditorGUI.EndChangeCheck())
                    continue;

                knot.Position = ToFloat3(tr.InverseTransformPoint(moved));
                spline[i] = knot;
                changed = true;
            }

            int selected = CineSplineEditor.s_SelectedPoint;
            if (selected < 0 || selected >= spline.Count)
                return changed;

            BezierKnot selectedKnot = spline[selected];
            Vector3 selectedWorld = tr.TransformPoint(ToVector3(selectedKnot.Position));
            EditorGUI.BeginChangeCheck();
            Vector3 positioned = Handles.PositionHandle(selectedWorld, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                selectedKnot.Position = ToFloat3(tr.InverseTransformPoint(positioned));
                spline[selected] = selectedKnot;
                changed = true;
            }

            if (cine.smooth)
            {
                if (DrawTangent(tr, spline, selected, true))
                    changed = true;
                if (DrawTangent(tr, spline, selected, false))
                    changed = true;
            }

            return changed;
        }

        static bool DrawTangent(Transform tr, Spline spline, int index, bool outgoing)
        {
            BezierKnot knot = spline[index];
            Vector3 pos = tr.TransformPoint(ToVector3(knot.Position));
            float3 localTangent = outgoing ? knot.TangentOut : knot.TangentIn;
            Vector3 worldTangent = tr.TransformVector(ToVector3(math.rotate(knot.Rotation, localTangent)));
            Vector3 handlePos = pos + worldTangent;
            Handles.DrawLine(pos, handlePos);
            float size = HandleUtility.GetHandleSize(handlePos) * 0.045f;
            EditorGUI.BeginChangeCheck();
            Vector3 moved = FreeMove(GUIUtility.GetControlID(FocusType.Passive), handlePos, size, Handles.DotHandleCap);
            if (!EditorGUI.EndChangeCheck())
                return false;

            spline.SetTangentMode(index, TangentMode.Broken);
            knot = spline[index];
            float3 rotated = ToFloat3(tr.InverseTransformVector(moved - pos));
            float3 local = math.rotate(math.inverse(knot.Rotation), rotated);
            if (outgoing)
                knot.TangentOut = local;
            else
                knot.TangentIn = local;
            spline[index] = knot;
            return true;
        }

        static Vector3 FreeMove(int id, Vector3 position, float size, Handles.CapFunction cap)
        {
#if UNITY_2022_1_OR_NEWER
            return Handles.FreeMoveHandle(id, position, size, Vector3.zero, cap);
#else
            return Handles.FreeMoveHandle(id, position, Quaternion.identity, size, Vector3.zero, cap);
#endif
        }

        static Session Bind(CineSpline cine)
        {
            int id = cine.GetInstanceID();
            Session session;
            if (!s_Sessions.TryGetValue(id, out session) || session.Go == null || session.Container == null)
            {
                session = CreateProxy();
                s_Sessions[id] = session;
                Refresh(cine, session);
            }
            else if (session.AssetStamp != cine.ContentHash)
                Refresh(cine, session);

            return session;
        }

        static void Refresh(CineSpline cine, Session session)
        {
            WriteUnity(cine, session);
            if (cine.smooth && !cine.HasCustomTangents)
                Bake(cine, session, false);
            else
                session.AssetStamp = cine.ContentHash;
        }

        static Session CreateProxy()
        {
            var go = new GameObject("CineSpline Unity Proxy");
            go.hideFlags = HideFlags.HideAndDontSave;
            var container = go.AddComponent<SplineContainer>();
            return new Session { Go = go, Container = container };
        }

        static void WriteUnity(CineSpline cine, Session session)
        {
            Spline spline = session.Container.Spline;
            if (spline == null)
            {
                session.Container.AddSpline();
                spline = session.Container.Spline;
            }

            int n = cine.knots.Length;
            spline.Clear();
            spline.Closed = cine.closed;
            if (!cine.smooth)
            {
                for (int i = 0; i < n; i++)
                    spline.Add(new BezierKnot(ToFloat3(cine.knots[i])), TangentMode.Linear);
                return;
            }

            if (!cine.HasCustomTangents)
            {
                for (int i = 0; i < n; i++)
                    spline.Add(new BezierKnot(ToFloat3(cine.knots[i])), TangentMode.AutoSmooth);
                return;
            }

            for (int i = 0; i < n; i++)
            {
                var knot = new BezierKnot(
                    ToFloat3(cine.knots[i]),
                    ToFloat3(cine.TangentIn(i)),
                    ToFloat3(cine.Tangent(i)),
                    quaternion.identity);
                spline.Add(knot, TangentMode.Broken);
            }
        }

        static void Bake(CineSpline cine, Session session, bool recordUndo)
        {
            Spline spline = session.Container.Spline;
            if (spline == null)
                return;

            if (recordUndo)
                Undo.RecordObject(cine, "编辑样条");
            int n = spline.Count;
            var knots = new Vector3[n];
            var tout = new Vector3[n];
            var tin = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                BezierKnot knot = spline[i];
                float3 pos = knot.Position;
                float3 pin = math.rotate(knot.Rotation, knot.TangentIn);
                float3 pout = math.rotate(knot.Rotation, knot.TangentOut);
                knots[i] = new Vector3(pos.x, pos.y, pos.z);
                tin[i] = new Vector3(pin.x, pin.y, pin.z);
                tout[i] = new Vector3(pout.x, pout.y, pout.z);
            }

            cine.ReplaceCurve(knots, tout, tin, spline.Closed);
            session.AssetStamp = cine.ContentHash;
            EditorUtility.SetDirty(cine);
            SceneView.RepaintAll();
        }

        static float3 ToFloat3(Vector3 v)
        {
            return new float3(v.x, v.y, v.z);
        }

        static Vector3 ToVector3(float3 v)
        {
            return new Vector3(v.x, v.y, v.z);
        }

        static void DisposeAll()
        {
            foreach (var pair in s_Sessions)
            {
                if (pair.Value.Go != null)
                    Object.DestroyImmediate(pair.Value.Go);
            }
            s_Sessions.Clear();
        }
    }
}
#endif
