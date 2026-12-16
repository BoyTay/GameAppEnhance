using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Adds hit spheres to a zombie's skeleton (head, chest, hips, arms, legs) so
/// bullets hit wherever the body actually is during its animations. The single
/// capsule on the root stays put while the animated body leans, lunges and
/// swings its arms, so shots at the visible body could miss it.
/// The spheres are triggers on the Zombie layer: they block nothing physically
/// but the gun's raycast hits them, and GetComponentInParent finds the zombie.
/// </summary>
public class ZombieHitboxes : MonoBehaviour
{
    private static readonly string[] BoneNames =
    {
        "Head", "Neck", "Spine2", "Spine", "Hips",
        "LeftArm", "RightArm", "LeftForeArm", "RightForeArm",
        "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg",
    };

    private static readonly float[] Radii =
    {
        0.14f, 0.09f, 0.21f, 0.19f, 0.18f,
        0.09f, 0.09f, 0.08f, 0.08f,
        0.11f, 0.11f, 0.09f, 0.09f,
    };

    private readonly List<Collider> hitboxes = new List<Collider>();

    public static void AddTo(GameObject zombie)
    {
        if (zombie.GetComponent<ZombieHitboxes>() == null)
        {
            zombie.AddComponent<ZombieHitboxes>().Build();
        }
    }

    public static void DisableOn(GameObject zombie)
    {
        ZombieHitboxes boxes = zombie.GetComponent<ZombieHitboxes>();
        if (boxes == null)
        {
            return;
        }

        foreach (Collider box in boxes.hitboxes)
        {
            if (box != null)
            {
                box.enabled = false;
            }
        }
    }

    private void Build()
    {
        int layer = gameObject.layer;
        Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            // Mixamo rigs name bones "mixamorig:Head" and so on.
            string name = t.name;
            int colon = name.LastIndexOf(':');
            if (colon >= 0)
            {
                name = name.Substring(colon + 1);
            }

            if (!bones.ContainsKey(name))
            {
                bones.Add(name, t);
            }
        }

        for (int i = 0; i < BoneNames.Length; i++)
        {
            Transform bone;
            if (!bones.TryGetValue(BoneNames[i], out bone))
            {
                continue;
            }

            GameObject box = new GameObject("Hitbox_" + BoneNames[i]);
            box.layer = layer;
            box.transform.SetParent(bone, false);

            // Undo the bone's scale so the radius is in metres.
            Vector3 s = bone.lossyScale;
            float scale = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            if (scale > 0.0001f)
            {
                box.transform.localScale = Vector3.one / scale;
            }

            SphereCollider sphere = box.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = Radii[i];
            hitboxes.Add(sphere);
        }
    }
}
