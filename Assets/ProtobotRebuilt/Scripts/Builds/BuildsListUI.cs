using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Protobot.Builds;
using UnityEngine.PlayerLoop;


namespace Protobot.UI {
    public class BuildsListUI : MonoBehaviour {
        private string PrefsKey => "recentBuilds";
        private int sizeLimit = 5;

        [SerializeField] private BuildsManager buildsManager;
        
        [SerializeField] private GameObject buildDisplayPrefab;
        [SerializeField] private List<BuildDisplayUI> loadedDisplays;
        [SerializeField] private RectTransform listContentRect;

        public static Action OnLoadError;

        private float displayHeight;
        private void Start() {
            buildsManager.OnLoadBuild.AddListener(b => AddPath(buildsManager.buildPath));
            buildsManager.OnSaveBuild.AddListener(b => AddPath(buildsManager.buildPath));
            
            displayHeight = buildDisplayPrefab.GetComponent<RectTransform>().sizeDelta.y + 5;
            
            UpdateUI();

            OnLoadError += UpdateUI;
        }

        public void AddPath(string path) {
            var paths = ReadPaths();
            // V2 (build 159): the same file opened by "C:/..." and "C:\..." was listed twice.
            path = Same(path);
            paths.RemoveAll(p => Same(p) == path);

            paths.Insert(0, path);
            
            if (paths.Count > sizeLimit)
                paths.RemoveAt(paths.Count - 1);
            
            SavePaths(paths);

            UpdateUI();
        }

        public void SavePaths(List<String> paths) {
            PlayerPrefs.SetString(PrefsKey, String.Join("\n", paths));
        }

        // V2 (build 159): one spelling per file (slashes) and each file once.
        private static string Same(string path) {
            if (string.IsNullOrEmpty(path)) return path;
            try { return Path.GetFullPath(path).Replace('/', '\\'); } catch { return path; }
        }

        public List<string> ReadPaths() => PlayerPrefs.GetString(PrefsKey).Split("\n").Select(Same)
            .GroupBy(p => p.ToLowerInvariant()).Select(g => g.First()).ToList();

        public List<string> GetPaths() {
            var paths = ReadPaths();

            bool removedPaths = false;
            foreach (string path in new List<string>(paths)) {
                if (!File.Exists(path)) {
                    paths.Remove(path);
                    removedPaths = true;
                }
            }

            if (removedPaths)
                SavePaths(paths);
            
            return paths;
        }

        public void UpdateUI() {
            DestroyLoadedDisplays();
            var buildPaths = GetPaths();

            for (int i = 0; i < buildPaths.Count; i++) {
                BuildDisplayUI newDisplayUI = Instantiate(buildDisplayPrefab).GetComponent<BuildDisplayUI>();
                RectTransform rect = newDisplayUI.GetComponent<RectTransform>();

                rect.SetParent(listContentRect);
                rect.anchoredPosition = new Vector2(0, i * -displayHeight);
                rect.localScale = Vector3.one;

                newDisplayUI.UpdateUI(buildPaths[i], buildsManager);

                loadedDisplays.Add(newDisplayUI);
            }

            listContentRect.sizeDelta = new Vector2(listContentRect.sizeDelta.x, buildPaths.Count * displayHeight);
        }

        public void DestroyLoadedDisplays() {
            foreach (BuildDisplayUI display in loadedDisplays) {
                Destroy(display.gameObject);
            }

            loadedDisplays = new List<BuildDisplayUI>();
        }
    }
}
