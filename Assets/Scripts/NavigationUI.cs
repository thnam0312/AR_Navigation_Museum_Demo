// Presents available exhibit destinations and connects navigation controls to the route manager

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class NavigationUI : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Dropdown destinationDropdown;
    public Button startButton;
    public Button stopButton;

    [Header("Navigation References")]
    public NavigationManager navigationManager;
    public Transform generatedFloor;

    private List<Transform> targets =
        new List<Transform>();

    // Load destinations and wire the navigation buttons
    private void Start()
    {
        LoadDestinations();

        startButton.onClick.AddListener(
            StartNavigation
        );

        stopButton.onClick.AddListener(
            StopNavigation
        );
    }

    // Populate the dropdown with exhibit destinations
    public void LoadDestinations()
    {
        targets.Clear();
        destinationDropdown.ClearOptions();

        List<string> options = new List<string>();

        foreach (Transform child in generatedFloor)
        {
            if (child.name.StartsWith("Target_"))
            {
                targets.Add(child);
            }
        }

        // Sort target IDs numerically so the dropdown order stays consistent
        targets.Sort((a, b) =>
        {
            int idA = int.Parse(
                a.name.Replace("Target_", "")
            );

            int idB = int.Parse(
                b.name.Replace("Target_", "")
            );

            return idA.CompareTo(idB);
        });

        foreach (Transform target in targets)
        {
            string id = target.name.Replace("Target_", "");

            switch (id)
            {
                case "303":
                    options.Add("Súng 60mm hải quân");
                    break;

                case "404":
                    options.Add("Giếng cạn");
                    break;

                case "505":
                    options.Add("Tượng bà mẹ");
                    break;

                default:
                    options.Add("Hiện vật " + id);
                    break;
            }
        }

        destinationDropdown.AddOptions(options);
        destinationDropdown.value = 0;
        destinationDropdown.RefreshShownValue();

        startButton.interactable = targets.Count > 0;

        Debug.Log("Loaded targets: " + targets.Count);
    }

    // Start navigation to the selected exhibit
    public void StartNavigation()
    {
        int index = destinationDropdown.value;

        if (index < 0 || index >= targets.Count)
            return;

        navigationManager.NavigateTo(targets[index]);
    }

    // Cancel the active navigation route
    public void StopNavigation()
    {
        navigationManager.StopNavigation();
    }
}