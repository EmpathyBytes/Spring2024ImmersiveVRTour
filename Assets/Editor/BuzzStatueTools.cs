#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EmpathyBytes.Buzz.EditorTools
{
    /// <summary>
    /// Swaps a scene's "PlaceholderStatue" for a real model (converted with Tools/statues/glb_to_obj.py).
    /// Menu: Buzz > Statues > Einstein: replace placeholder. Add more entries the same way for other statues.
    /// </summary>
    public static class BuzzStatueTools
    {
        [MenuItem("Buzz/Statues/Einstein: replace placeholder")]
        public static void Einstein()
        {
            Swap("Assets/Scenes/OnboardingEinstein.unity", "PlaceholderStatue", "Assets/Models/Statues/Einstein.obj",
                 "Assets/Models/Statues/Einstein_basecolor.png", "Assets/Models/Statues/Einstein.mat", 1.2f, 0.4f);
        }

        /// <param name="targetWidth">Statue width in metres in the scene.</param>
        /// <param name="baseY">Height of the pedestal top the statue sits on.</param>
        private static void Swap(string scenePath, string placeholderPrefix, string modelPath, string texPath, string matPath, float targetWidth, float baseY)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (model == null || tex == null) { Debug.LogError("Buzz statue: missing model or texture " + modelPath); return; }

            // URP Lit material with the statue's colour texture.
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            // Optional tangent-space normal map next to the colour texture (Name_basecolor.png -> Name_normal.png): bronze surface detail.
            string nrmPath = texPath.Replace("_basecolor", "_normal");
            var imp = AssetImporter.GetAtPath(nrmPath) as TextureImporter;
            if (imp != null)
            {
                if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
                if (nrm != null && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", nrm); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.45f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.45f);
            EditorUtility.SetDirty(mat);

            Vector3 pos = new Vector3(0f, 0f, 0f);
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name.StartsWith(placeholderPrefix)) { pos = go.transform.position; Object.DestroyImmediate(go); break; }
            }
            foreach (var go in scene.GetRootGameObjects()) if (go.name == "Statue") { Object.DestroyImmediate(go); break; }

            var statue = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            statue.name = "Statue";
            statue.transform.rotation = Quaternion.Euler(0f, 180f, 0f);   // models export facing -Z; the visitor stands at -Z looking +Z
            foreach (var r in statue.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;

            // Scale to the target width, then stand it on the pedestal top.
            var b = Bounds(statue);
            float s = targetWidth / Mathf.Max(b.size.x, b.size.z);
            statue.transform.localScale = Vector3.one * s;
            b = Bounds(statue);
            statue.transform.position = new Vector3(pos.x, 0f, pos.z);
            b = Bounds(statue);
            statue.transform.position += new Vector3(0f, baseY - b.min.y, 0f);   // bottom of the statue sits on the pedestal top
            foreach (var mf in statue.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.GetComponent<MeshCollider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Buzz statue: placed " + modelPath + " at width " + targetWidth + " m");
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }
    }
}
#endif
