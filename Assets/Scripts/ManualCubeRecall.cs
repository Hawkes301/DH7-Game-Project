using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInteraction))]
public class ManualCubeRecall : MonoBehaviour
{
    private PlayerInteraction interaction;

    private void Awake()
    {
        interaction = GetComponent<PlayerInteraction>();
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            RecallCubes();
        }
    }

    private void RecallCubes()
    {
        interaction.ReleaseHeldObject();

        ObjectRecall[] cubes =
            FindObjectsByType<ObjectRecall>(
                FindObjectsSortMode.None
            );

        foreach (ObjectRecall cube in cubes)
        {
            cube.Recall();
        }

        Debug.Log("Puzzle cubes recalled");
    }
}