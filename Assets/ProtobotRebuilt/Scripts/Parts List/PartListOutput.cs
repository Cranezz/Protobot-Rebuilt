using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System.IO;
using SFB;
using Protobot.Builds.Windows;
using Protobot.Builds;
using DG.Tweening.Plugins.Core.PathCore;
using System.Security.Cryptography;
using Parts_List;

public class PartListOutput : MonoBehaviour
{
    [SerializeField] string partsList;
    [SerializeField] static Dictionary<string, int> partCount = new Dictionary<string, int>();
    [SerializeField] private WeightDisplay weightDisplay; // Reference to WeightDisplay component
    private float totalWeight = 0f; // Total weight of parts

    // Event to notify weight change
    public delegate void WeightUpdated(float newWeight);
    public event WeightUpdated OnWeightUpdated;

    // V2: undo and redo change which parts exist without telling the weight display; recount after every change.
    private void OnEnable() => Protobot.StateSystems.StateSystem.OnChangeState += CalculatePartsList;
    private void OnDisable() => Protobot.StateSystems.StateSystem.OnChangeState -= CalculatePartsList;

    // V2 (build 108): counts the parts and their weight once per change; the text (only the file uses it) is made when
    // it's saved. It made the text after every change and looked every part kind up with FindObjectsOfType again (n²):
    // 200 ms a change on a 731-part robot, twice per part placed (Placement calls it too).
    private readonly Dictionary<string, float> weightOf = new Dictionary<string, float>();

    public void CalculatePartsList()
    {
        var parts = FindObjectsByType<PartName>(FindObjectsSortMode.None);
        partCount = new Dictionary<string, int>();
        weightOf.Clear();
        totalWeight = 0f;
        foreach (PartName part in parts)
        {
            var key = part.name;
            var weight = part.GetWeight();
            if (partCount.ContainsKey(key)) partCount[key]++;
            else
            {
                partCount[key] = 1;
                weightOf[key] = weight;
            }
            totalWeight += weight;
        }
        OnWeightUpdated?.Invoke(totalWeight);
        partsList = null;   // made again when it's saved
    }

        private void BuildPartsListString()
        {
            if (partCount.Count == 0) CalculatePartsList();
            var sorted = partCount.OrderByDescending(pair => pair.Value);
            var text = new System.Text.StringBuilder();
            text.Append("======DISCLAIMER======\nHS is an abbreviation of High Strength\nNumbers inside of () are used to represent the hole count, for example C-Channel 1x2x1 (25) means the C-Channel is 25 holes long\n======================\n");
            text.Append($"\nTotal Estimated Weight: {totalWeight} lbs\n\n======PARTS LIST======\n");
            foreach (var pair in sorted)
            {
                var weight = weightOf.TryGetValue(pair.Key, out var w) ? w : 0f;
                if (weight != 0) text.Append($"{pair.Key} x{pair.Value} ({(weight * pair.Value):F6} lbs)\n");
                else text.Append($"{pair.Key} x{pair.Value} (Weight not found)\n");
            }
            partsList = text.ToString();
        }

        // New method to save the parts list to a file
        public void SavePartsListToFile()
        {
            string fileLocation = GetFileLocation();

            if (!string.IsNullOrEmpty(fileLocation))
            {
                if (partsList == null) BuildPartsListString();   // V2 (build 108): made when saved
                File.WriteAllText(fileLocation, partsList);
            }
        }

        public float GetTotalWeight()
        {
            return totalWeight;
        }

        public string GetFileLocation()
        {
            //allows the user to specify the file path to save the txt file to
            var path = StandaloneFileBrowser.SaveFilePanel("Save Parts List", "", "Parts", "txt");
            Protobot.InputEvents.TextInput.AfterFileWindow();  // V2: typing in the file window isn't shortcuts
            return path;
        }
}
