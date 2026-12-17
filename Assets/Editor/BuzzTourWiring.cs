#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace EmpathyBytes.Buzz.EditorTools
{
    /// <summary>Editor helpers for wiring statue scenes into the tour (Buzz > Tour menu).</summary>
    public static class BuzzTourWiring
    {
        static string Path(Transform t) { return t.parent == null ? t.name : Path(t.parent) + "/" + t.name; }

        static string Ref(SerializedProperty p)
        {
            var o = p.objectReferenceValue; if (o == null) return "null";
            var c = o as Component; var g = o as GameObject;
            return c != null ? Path(c.transform) + " (" + c.GetType().Name + ")" : g != null ? Path(g.transform) : o.name;
        }

        [MenuItem("Buzz/Tour/Report details")]
        public static void Details()
        {
            var sb = new StringBuilder();
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Music Room.unity", OpenSceneMode.Single);
            foreach (var go in sc.GetRootGameObjects())
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && mb.GetType().Name == "ExitButton")
                    {
                        sb.AppendLine("ExitButton on " + Path(mb.transform) + " parentRoot children:");
                        var so = new SerializedObject(mb); var it = so.GetIterator(); it.NextVisible(true);
                        while (it.NextVisible(false)) sb.AppendLine("  " + it.name + " = " + (it.propertyType == SerializedPropertyType.ObjectReference ? Ref(it) : it.propertyType == SerializedPropertyType.String ? it.stringValue : it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString() : "?"));
                        var root = mb.transform.parent != null ? mb.transform.parent : mb.transform;
                        foreach (var t in root.GetComponentsInChildren<Transform>(true)) sb.AppendLine("  tree: " + Path(t) + " comps=" + string.Join(",", System.Array.ConvertAll(t.GetComponents<Component>(), c => c == null ? "null" : c.GetType().Name)));
                    }
            sc = EditorSceneManager.OpenScene("Assets/Scenes/Main Menu.unity", OpenSceneMode.Single);
            foreach (var go in sc.GetRootGameObjects())
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && mb.GetType().Name == "FingerDistanceEventHandler" && mb.name.StartsWith("Music"))
                    {
                        var so = new SerializedObject(mb); var it = so.GetIterator(); it.NextVisible(true);
                        while (it.NextVisible(false)) sb.AppendLine("  FDEH." + it.name + " = " + (it.propertyType == SerializedPropertyType.ObjectReference ? Ref(it) : it.propertyType == SerializedPropertyType.String ? it.stringValue : it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString() : "?"));
                        var card = so.FindProperty("infoCard").objectReferenceValue as GameObject;
                        if (card != null) foreach (var t in card.GetComponentsInChildren<Component>(true))
                        {
                            if (t == null) continue;
                            var tp = t.GetType().Name; var ts = new SerializedObject(t).FindProperty("m_text");
                            sb.AppendLine("  card " + Path(t.transform) + " " + tp + " pos=" + t.transform.position + " scale=" + t.transform.lossyScale + (ts != null ? " text=" + ts.stringValue : ""));
                        }
                    }
            System.IO.File.WriteAllText("Temp/buzz_details.txt", sb.ToString());
            Debug.Log("Buzz details written");
        }

        static GameObject FindByPath(Scene sc, string path)
        {
            foreach (var go in sc.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (Path(t) == path) return t.gameObject;
            return null;
        }
        static void SetRef(SerializedObject so, string prop, Object v) { if (v is Transform) v = ((Transform)v).gameObject; so.FindProperty(prop).objectReferenceValue = v; }

        /// <summary>Adds an Einstein map button to Main Menu, a VR rig + exit button to the Einstein scene, and the scene to the build.</summary>
        [MenuItem("Buzz/Tour/Wire Einstein scene into the tour")]
        public static void WireEinstein()
        {
            const string menuPath = "Assets/Scenes/Main Menu.unity", einPath = "Assets/Scenes/OnboardingEinstein.unity", musicPath = "Assets/Scenes/Music Room.unity";
            // 1) Main Menu: clone the Music Room poke cube + info card
            var menu = EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Single);
            foreach (var n in new[] { "gatechcampus-v6/Einstein Statue Poke Cube", "gatechcampus-v6/Einstein Statue Info Card" })
            { var old = FindByPath(menu, n); if (old != null) Object.DestroyImmediate(old); }
            var cube = FindByPath(menu, "gatechcampus-v6/Music Room Poke Cube");
            var card = FindByPath(menu, "gatechcampus-v6/Music Room Info Card");
            var newCube = Object.Instantiate(cube, cube.transform.parent); newCube.name = "Einstein Statue Poke Cube";
            var newCard = Object.Instantiate(card, card.transform.parent); newCard.name = "Einstein Statue Info Card";
            Vector3 cubePos = new Vector3(-0.05f, 0.94f, 0.33f);                      // by Crosland Tower / the library, where Tech Green is; clear of the other cubes (hover distance 0.1)
            newCube.transform.position = cubePos;
            newCard.transform.position = cubePos + (card.transform.position - cube.transform.position);
            foreach (var tx in newCard.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tx.name.StartsWith("Primary")) tx.text = "Einstein Statue on Tech Green";
                else if (tx.name.StartsWith("Secondary")) tx.text = "Meet Robert Berks' bronze Albert Einstein, the statue on Tech Green. Walk up close and learn about the sculpture and its artist.";
            }
            var fd = newCube.GetComponent("FingerDistanceEventHandler");
            var so = new SerializedObject(fd);
            so.FindProperty("sceneName").stringValue = "OnboardingEinstein";
            SetRef(so, "infoCard", newCard);
            SetRef(so, "audio", newCube.GetComponent<AudioSource>());
            so.ApplyModifiedProperties();
            newCard.SetActive(card.activeSelf);
            EditorSceneManager.MarkSceneDirty(menu); EditorSceneManager.SaveScene(menu);

            // 2) Einstein scene: VR rig + exit button copied from Music Room
            var ein = EditorSceneManager.OpenScene(einPath, OpenSceneMode.Single);
            var music = EditorSceneManager.OpenScene(musicPath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(ein);
            foreach (var n in new[] { "OVRCameraRig Variant", "ExitButton1", "Main Camera" })
                foreach (var go in ein.GetRootGameObjects()) if (go.name == n) { Object.DestroyImmediate(go); break; }
            var rig = Object.Instantiate(FindByPath(music, "OVRCameraRig Variant"));   // copy of the tour's rig incl. its hand/controller pokers
            rig.name = "OVRCameraRig Variant"; SceneManager.MoveGameObjectToScene(rig, ein);
            rig.transform.position = new Vector3(0f, 0f, -3.2f); rig.transform.rotation = Quaternion.identity;
            var srcExit = FindByPath(music, "Music_Room/ExitButton1");
            var exit = Object.Instantiate(srcExit); exit.name = "ExitButton1";
            SceneManager.MoveGameObjectToScene(exit, ein);
            exit.transform.SetParent(null);
            exit.transform.localScale = srcExit.transform.lossyScale;
            exit.transform.position = new Vector3(-0.5f, 1.2f, -2.6f);
            { var dbg = new StringBuilder(); foreach (var t in rig.GetComponentsInChildren<Transform>(true)) dbg.AppendLine(Path(t));
              System.IO.File.WriteAllText("Temp/buzz_rig.txt", dbg.ToString()); }
            var eb = exit.GetComponentInChildren<MonoBehaviour>(true);
            foreach (var m in exit.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null && m.GetType().Name == "ExitButton") eb = m;
            var eso = new SerializedObject(eb);
            SetRef(eso, "leftIndex", rig.transform.Find("OVRInteraction/OVRHands/LeftHand/HandInteractorsLeft/HandPokeInteractor/HandIndexFingertip"));
            SetRef(eso, "rightIndex", rig.transform.Find("OVRInteraction/OVRHands/RightHand/HandInteractorsRight/HandPokeInteractor/HandIndexFingertip"));
            SetRef(eso, "leftControllerIndex", rig.transform.Find("OVRInteraction/OVRControllers/LeftController/ControllerInteractors/ControllerPokeInteractor/PokeLocation"));
            SetRef(eso, "rightControllerIndex", rig.transform.Find("OVRInteraction/OVRControllers/RightController/ControllerInteractors/ControllerPokeInteractor/PokeLocation"));
            SetRef(eso, "OVRCameraRig", rig);
            SetRef(eso, "buzzSound", eb.GetComponent<AudioSource>());
            eso.FindProperty("sceneName").stringValue = "Main Menu";
            eso.ApplyModifiedProperties();
            EditorSceneManager.CloseScene(music, true);
            EditorSceneManager.MarkSceneDirty(ein); EditorSceneManager.SaveScene(ein);

            // 3) Build settings
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(x => x.path == einPath)) list.Add(new EditorBuildSettingsScene(einPath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Buzz tour: Einstein scene wired (map cube, rig, exit button, build settings)");
        }

        [MenuItem("Buzz/Tour/Report scene switchers")]
        public static void Report()
        {
            var sb = new StringBuilder();
            foreach (var sp in new[] { "Assets/Scenes/Main Menu.unity", "Assets/Scenes/Music Room.unity", "Assets/Scenes/OnboardingEinstein.unity" })
            {
                var sc = EditorSceneManager.OpenScene(sp, OpenSceneMode.Single);
                sb.AppendLine("=== " + sp);
                foreach (var go in sc.GetRootGameObjects())
                    foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (mb == null) continue;
                        string tn = mb.GetType().Name;
                        if (tn != "FingerDistanceEventHandler" && tn != "ExitButton" && tn != "ExitThroughEyes") continue;
                        var so = new SerializedObject(mb);
                        var sn = so.FindProperty("sceneName");
                        sb.AppendLine(tn + " | " + Path(mb.transform) + " | scene=" + (sn != null ? sn.stringValue : "?") + " | pos=" + mb.transform.position
                            + " | prefab=" + PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(mb.gameObject));
                    }
                foreach (var go in sc.GetRootGameObjects())
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                        if (t.name.Contains("OVRCameraRig") || t.name.Contains("OVRPlayer") || t.name == "Main Camera")
                            sb.AppendLine("RIG | " + Path(t) + " | pos=" + t.position + " | prefab=" + PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject));
            }
            System.IO.File.WriteAllText("Temp/buzz_report.txt", sb.ToString());
            Debug.Log("Buzz report written");
        }
    }
}
#endif
