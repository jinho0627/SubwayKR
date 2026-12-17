// 개발 보조용 검사 도구: 열린 씬의 계층·컴포넌트·위치를 텍스트로 남긴다. 게임 동작과 무관.
// 인자는 Temp/ClaudeBridge/arg.txt 에서 읽는다.
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubwayEdu.EditorTools
{
    public static class EduInspect
    {
        const string ArgFile = "Temp/ClaudeBridge/arg.txt";
        static string Arg => File.Exists(ArgFile) ? File.ReadAllText(ArgFile).Trim() : "";

        // arg: "depth|filter"  (filter 이 비면 전체)
        public static string Dump()
        {
            var parts = Arg.Split('|');
            int depth = parts.Length > 0 && int.TryParse(parts[0], out var d) ? d : 2;
            string filter = parts.Length > 1 ? parts[1] : "";
            var sb = new StringBuilder();
            sb.AppendLine("scene " + SceneManager.GetActiveScene().path);
            foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (filter != "")
                {
                    foreach (var t in g.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains(filter)))
                        Write(sb, t, 0, depth, true);
                }
                else Write(sb, g.transform, 0, depth, false);
            }
            File.WriteAllText("Temp/ClaudeBridge/dump.txt", sb.ToString());
            return "lines " + sb.ToString().Split('\n').Length;
        }

        // 발광(Emission) 재질 목록: 재질 이름, 색, 쓰는 렌더러 수와 예시 경로
        public static string Emissive()
        {
            var sb = new StringBuilder();
            var map = new System.Collections.Generic.Dictionary<Material, System.Collections.Generic.List<string>>();
            foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!m || !m.HasProperty("_EmissionColor")) continue;
                        var c = m.GetColor("_EmissionColor");
                        if (c.maxColorComponent < .01f || !m.IsKeywordEnabled("_EMISSION")) continue;
                        if (!map.TryGetValue(m, out var l)) map[m] = l = new System.Collections.Generic.List<string>();
                        l.Add(GetPath(r.transform));
                    }
            foreach (var kv in map)
                sb.AppendLine($"{kv.Key.name} [{AssetDatabase.GetAssetPath(kv.Key)}] e={kv.Key.GetColor("_EmissionColor")} n={kv.Value.Count} ex={kv.Value[0]}");
            File.WriteAllText("Temp/ClaudeBridge/dump.txt", sb.ToString());
            return "ok";
        }

        // arg: "depth|prefabPath;prefabPath..."
        public static string DumpPrefab()
        {
            var parts = Arg.Split('|');
            int depth = int.Parse(parts[0]);
            var sb = new StringBuilder();
            foreach (var path in parts[1].Split(';'))
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                sb.AppendLine("== " + path);
                Write(sb, root.transform, 0, depth, false);
                PrefabUtility.UnloadPrefabContents(root);
            }
            File.WriteAllText("Temp/ClaudeBridge/dump.txt", sb.ToString());
            return "ok";
        }

        static void Write(StringBuilder sb, Transform t, int level, int max, bool path)
        {
            var comps = string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name));
            var missing = t.GetComponents<Component>().Count(c => c == null);
            string name = path ? GetPath(t) : t.name;
            var r = t.GetComponent<Renderer>();
            string b = r ? $" bounds c{r.bounds.center:F2} s{r.bounds.size:F2}" : "";
            string pf = PrefabUtility.IsPartOfPrefabInstance(t.gameObject) && PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject) == t.gameObject
                ? " [prefab " + Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject))) + "]" : "";
            sb.AppendLine($"{new string(' ', level * 2)}{(t.gameObject.activeSelf ? "" : "(off) ")}{name} p{t.position:F2} r{t.eulerAngles:F0} ch{t.childCount}{pf} [{comps}]{(missing > 0 ? " MISSING " + missing : "")}{b}");
            if (level >= max) return;
            foreach (Transform c in t) Write(sb, c, level + 1, max, false);
        }

        static string GetPath(Transform t) => t.parent ? GetPath(t.parent) + "/" + t.name : t.name;
        public static string Ray()
        {
            var a = System.IO.File.ReadAllText("Temp/ClaudeBridge/arg.txt").Split('|');
            UnityEngine.Vector3 V(string s) { var p = s.Split(','); return new UnityEngine.Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)); }
            UnityEngine.Physics.SyncTransforms();
            return UnityEngine.Physics.Raycast(V(a[0]), V(a[1]), out var h, 50) ? $"hit {h.collider.name} at {h.point}" : "no hit";
        }    // 검수용: 마개를 뺀 상태의 마스크만 임시 프리팹으로 저장 (촬영 후 삭제)
        public static string MaskNoCapsPreview()
        {
            const string src = "Assets/Project_Subway/Education/Prefabs/EscapeMask_Training.prefab", dst = "Assets/Project_Subway/Education/Prefabs/_Preview_MaskNoCaps.prefab";
            var g = UnityEditor.PrefabUtility.LoadPrefabContents(src);
            foreach (var n in new[] { "FrontCap", "BackCap" }) { var t = g.transform.Find(n); if (t) UnityEngine.Object.DestroyImmediate(t.gameObject); }
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(g, dst);
            UnityEditor.PrefabUtility.UnloadPrefabContents(g);
            return dst;
        }    public static string RigDiag()
        {
            var sb = new System.Text.StringBuilder();
            void C<T>() where T : UnityEngine.Object { var a = UnityEngine.Object.FindObjectsByType(typeof(T), UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None); sb.AppendLine($"{typeof(T).Name}: {a.Length} " + string.Join(", ", System.Linq.Enumerable.Select(a, x => (x as UnityEngine.Component)?.gameObject.name))); }
            C<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
            C<UnityEngine.EventSystems.EventSystem>();
            C<UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule>();
            C<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>();
            C<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>();
            foreach (var iam in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
                sb.AppendLine($"IAM enabled={iam.enabled} assets={iam.actionAssets.Count} {string.Join(",", System.Linq.Enumerable.Select(iam.actionAssets, a => a ? a.name : "null"))}");
            foreach (var nf in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
            {
                sb.AppendLine($"NF {nf.transform.parent.name}/{nf.name} active={nf.gameObject.activeInHierarchy} enabled={nf.enabled} mgr={(nf.interactionManager ? nf.interactionManager.name : "null")} layers={nf.interactionLayers.value} near={nf.enableNearCasting} far={nf.enableFarCasting}");
                sb.AppendLine($"   select mode={nf.selectInput.inputSourceMode} action={nf.selectInput.inputActionPerformed?.name}/{nf.selectInput.inputActionReferencePerformed?.name}  activate mode={nf.activateInput.inputSourceMode} ref={nf.activateInput.inputActionReferencePerformed?.name}");
                var nc = nf.nearInteractionCaster as UnityEngine.Component; var fc = nf.farInteractionCaster as UnityEngine.Component;
                sb.AppendLine($"   nearCaster={(nc ? nc.GetType().Name + "@" + nc.name : "null")} farCaster={(fc ? fc.GetType().Name + "@" + fc.name : "null")}");
                foreach (var cc in nf.GetComponentsInChildren<UnityEngine.Component>(true)) if (cc && cc.GetType().Name.Contains("Caster")) { var so = new UnityEditor.SerializedObject(cc); var p = so.FindProperty("m_PhysicsLayerMask"); var tm = so.FindProperty("m_PhysicsTriggerInteraction"); sb.AppendLine($"   caster {cc.GetType().Name} mask={(p != null ? p.intValue : -999)} trig={(tm != null ? tm.enumValueIndex : -1)} enabled={(cc as UnityEngine.Behaviour)?.enabled}"); }
            }
            var ints = UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
            sb.AppendLine($"interactables {ints.Length}; layers: " + string.Join(",", System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(ints, x => x.interactionLayers.value))) + " ; mgrs: " + string.Join(",", System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(ints, x => x.interactionManager ? x.interactionManager.name : "null"))));
            sb.AppendLine("collider layers: " + string.Join(",", System.Linq.Enumerable.Distinct(System.Linq.Enumerable.SelectMany(ints, x => System.Linq.Enumerable.Select(x.colliders, c => c ? UnityEngine.LayerMask.LayerToName(c.gameObject.layer) + (c.isTrigger ? "(T)" : "") : "null")))));
            System.IO.File.WriteAllText("Temp/ClaudeBridge/rigdiag.txt", sb.ToString());
            return "ok";
        }    public static string TpdDiag()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
            {
                string B(UnityEngine.InputSystem.InputActionProperty p) => p.reference ? p.reference.name : (p.action != null ? p.action.name + ":" + string.Join(";", System.Linq.Enumerable.Select(p.action.bindings, b => b.path)) : "none");
                sb.AppendLine($"TPD {t.gameObject.name} active={t.gameObject.activeInHierarchy} enabled={t.enabled} type={t.trackingType} pos={B(t.positionInput)} rot={B(t.rotationInput)} state={B(t.trackingStateInput)} ignoreState={t.ignoreTrackingState}");
            }
            foreach (var m in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
                sb.AppendLine($"Modality L={(m.leftController ? m.leftController.name + ":" + m.leftController.activeSelf : "null")} R={(m.rightController ? m.rightController.name + ":" + m.rightController.activeSelf : "null")} LH={(m.leftHand ? m.leftHand.name : "null")} RH={(m.rightHand ? m.rightHand.name : "null")}");
            System.IO.File.WriteAllText("Temp/ClaudeBridge/rigdiag.txt", sb.ToString());
            return "ok";
        }    public static string ExtDump()
        {
            var sb = new System.Text.StringBuilder();
            var t = UnityEngine.GameObject.Find("Extinguisher");
            foreach (var x in t.GetComponentsInChildren<UnityEngine.Transform>(true))
            {
                var r = x.GetComponent<UnityEngine.Renderer>();
                sb.AppendLine($"{x.name} parent={x.parent.name} lp={t.transform.InverseTransformPoint(x.position).ToString("F3")} " + (r ? "bounds(local)=" + t.transform.InverseTransformPoint(r.bounds.min).ToString("F3") + ".." + t.transform.InverseTransformPoint(r.bounds.max).ToString("F3") : ""));
            }
            var ic = UnityEngine.GameObject.Find("EmergencyIntercom");
            if (ic) foreach (var x in ic.GetComponentsInChildren<UnityEngine.Transform>(true)) sb.AppendLine($"IC {x.name} parent={x.parent.name} pos={x.position.ToString("F3")}");
            System.IO.File.WriteAllText("Temp/ClaudeBridge/rigdiag.txt", sb.ToString());
            return "ok";
        }    public static string FontDiag()
        {
            var fa = EduFont.Get();
            var g = new UnityEngine.GameObject("tmp_test", typeof(UnityEngine.RectTransform), typeof(TMPro.TextMeshProUGUI));
            var t = g.GetComponent<TMPro.TextMeshProUGUI>();
            string r = $"fa={(fa ? fa.name : "null")} atlasTex={(fa && fa.atlasTextures != null ? fa.atlasTextures.Length : -1)} tex0={(fa && fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] ? "ok" : "null")} mat={(fa && fa.material ? fa.material.shader.name : "null")} t={(t ? "ok" : "null")} src={(fa ? (fa.sourceFontFile ? "ok" : "null") : "-")} chars={(fa ? fa.characterTable.Count : 0)}";
            UnityEngine.Object.DestroyImmediate(g);
            System.IO.File.WriteAllText("Temp/ClaudeBridge/rigdiag.txt", r);
            return "ok";
        }    public static string HudFill()
        {
            // arg: "situation|objective|hint|toast|subtitle|checklist"
            var parts = System.IO.File.ReadAllText("Temp/ClaudeBridge/arg.txt").Split('|');
            var g = UnityEngine.Object.FindAnyObjectByType<SubwayEdu.EduGuide>(UnityEngine.FindObjectsInactive.Include);
            var cam = UnityEngine.Camera.main;
            TMPro.TMP_Text[] ts = { g.situationText, g.objectiveText, g.hintText, g.toastText, g.subtitleText, g.checklistText };
            for (int i = 0; i < ts.Length && i < parts.Length; i++) if (ts[i]) { ts[i].text = parts[i].Replace("\\n", "\n"); ts[i].ForceMeshUpdate(); }
            if (g.checklistPanel) g.checklistPanel.SetActive(parts.Length > 5 && parts[5].Length > 0); if (g.resultPanel) g.resultPanel.SetActive(false);
            var report = new System.Text.StringBuilder();
            foreach (var t in ts) if (t) { var r = t.rectTransform.rect; report.AppendLine($"{t.name}: size={t.fontSize:F0} pref={t.preferredHeight:F0} box={r.height:F0} overflow={t.isTextOverflowing}"); }
            g.transform.position = cam.transform.position + cam.transform.forward * 1.6f; g.transform.rotation = UnityEngine.Quaternion.LookRotation(cam.transform.forward);
            report.AppendLine($"cam {cam.transform.position.x:F3},{cam.transform.position.y:F3},{cam.transform.position.z:F3} yaw {cam.transform.eulerAngles.y:F1} hud {g.transform.position}");
            System.IO.File.WriteAllText("Temp/ClaudeBridge/rigdiag.txt", report.ToString());
            UnityEditor.SceneView.RepaintAll();
            return "ok";
        }    public static string FindNamed()
        {
            var n = System.IO.File.ReadAllText("Temp/ClaudeBridge/arg.txt").Trim();
            var sb = new System.Text.StringBuilder();
            foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
                if (t.name.Contains(n)) { var path = t.name; for (var p = t.parent; p; p = p.parent) path = p.name + "/" + path; var r = t.GetComponent<UnityEngine.Renderer>(); sb.AppendLine(path + " pos=" + t.position.ToString("F3") + (r ? " bmin=" + r.bounds.min.ToString("F3") + " bmax=" + r.bounds.max.ToString("F3") : "") + " active=" + t.gameObject.activeInHierarchy + (r ? " mat=" + string.Join(",", System.Linq.Enumerable.Select(r.sharedMaterials, m => m ? m.name : "null")) : "")); }
            System.IO.File.WriteAllText("Temp/ClaudeBridge/rigdiag.txt", sb.ToString());
            return "ok";
        }    public static string DumpUnder()
        {
            // arg: name|x,y,z  -> nearest object with that name; dumps children with local pos/rot and bounds
            var a = System.IO.File.ReadAllText("Temp/ClaudeBridge/arg.txt").Trim().Split('|');
            var p = a[1].Split(','); var at = new UnityEngine.Vector3(float.Parse(p[0]), float.Parse(p[1]), float.Parse(p[2]));
            UnityEngine.Transform best = null; float bd = 1e9f;
            foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
                if (t.name == a[0]) { var d = (t.position - at).sqrMagnitude; if (d < bd) { bd = d; best = t; } }
            var sb = new System.Text.StringBuilder();
            foreach (var t in best.GetComponentsInChildren<UnityEngine.Transform>(true))
            {
                var r = t.GetComponent<UnityEngine.Renderer>(); var col = t.GetComponent<UnityEngine.Collider>();
                sb.AppendLine($"{new string(' ', Depth(t, best) * 2)}{t.name} lp={t.localPosition.ToString("F3")} le={t.localEulerAngles.ToString("F0")} wpos={t.position.ToString("F3")} fwd={t.forward.ToString("F2")} up={t.up.ToString("F2")}" + (r ? $" b={r.bounds.min.ToString("F3")}..{r.bounds.max.ToString("F3")}" : "") + (col ? " col" : ""));
            }
            System.IO.File.WriteAllText("Temp/ClaudeBridge/rigdiag.txt", sb.ToString());
            return "ok";
        }
        static int Depth(UnityEngine.Transform t, UnityEngine.Transform root) { int d = 0; for (var x = t; x && x != root; x = x.parent) d++; return d; }    // arg: name|x,y,z|ex,ey,ez  -> nearest named object's localEulerAngles (scene not saved)
        public static string PoseNamed()
        {
            var a = System.IO.File.ReadAllText("Temp/ClaudeBridge/arg.txt").Trim().Split('|');
            var p = a[1].Split(','); var at = new UnityEngine.Vector3(float.Parse(p[0]), float.Parse(p[1]), float.Parse(p[2]));
            var e = a[2].Split(',');
            UnityEngine.Transform best = null; float bd = 1e9f;
            foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
                if (t.name == a[0]) { var d = (t.position - at).sqrMagnitude; if (d < bd) { bd = d; best = t; } }
            best.localEulerAngles = new UnityEngine.Vector3(float.Parse(e[0]), float.Parse(e[1]), float.Parse(e[2]));
            return "posed " + best.name;
        }
        // arg: on|off -> mask vision frame; reports main camera pose
        public static string MaskOn()
        {
            var on = System.IO.File.ReadAllText("Temp/ClaudeBridge/arg.txt").Trim() == "on";
            var v = UnityEngine.Object.FindFirstObjectByType<SubwayEdu.EduMaskVision>(UnityEngine.FindObjectsInactive.Include);
            v.frame.SetActive(on);
            var cam = UnityEngine.Camera.main.transform;
            return "mask " + on + " cam " + cam.position.ToString("F2") + " " + cam.eulerAngles.ToString("F0");
        }    public static string LightsNear()
        {
            var p = System.IO.File.ReadAllText("Temp/ClaudeBridge/arg.txt").Trim().Split(','); var at = new UnityEngine.Vector3(float.Parse(p[0]), float.Parse(p[1]), float.Parse(p[2])); float rad = float.Parse(p[3]);
            var sb = new System.Text.StringBuilder();
            foreach (var l in UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None))
                if (l.enabled && (l.transform.position - at).magnitude < rad) sb.AppendLine($"{UnityEditor.AnimationUtility.CalculateTransformPath(l.transform, null)} {l.type} I={l.intensity} R={l.range} col={l.color} pos={l.transform.position.ToString("F2")}");
            System.IO.File.WriteAllText("Temp/ClaudeBridge/rigdiag.txt", sb.ToString()); return "ok";
        }}
}
