using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class TerrainTreeRemover : EditorWindow
{
    [MenuItem("Tools/Remove Trees from Selected Terrains")]
    public static void RemoveTreesFromSelectedTerrains()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects.Length == 0)
        {
            Debug.LogWarning("No objects selected. Please select Terrain objects.");
            return;
        }

        int terrainCount = 0;
        int totalTreesRemoved = 0;

        foreach (GameObject obj in selectedObjects)
        {
            Terrain terrain = obj.GetComponent<Terrain>();
            if (terrain != null && terrain.terrainData != null)
            {
                terrainCount++;
                int count = terrain.terrainData.treeInstanceCount;
                
                // 🔹 Clear all tree instances
                terrain.terrainData.treeInstances = new TreeInstance[0];
                
                // 🔹 Remove missing prototypes (prefabs that are null)
                List<TreePrototype> validPrototypes = new List<TreePrototype>();
                foreach (TreePrototype tp in terrain.terrainData.treePrototypes)
                {
                    if (tp.prefab != null)
                    {
                        validPrototypes.Add(tp);
                    }
                }
                
                int missingCount = terrain.terrainData.treePrototypes.Length - validPrototypes.Count;
                terrain.terrainData.treePrototypes = validPrototypes.ToArray();

                // 🔹 Remove missing Detail Prototypes (Grass/Rocks)
                List<DetailPrototype> validDetails = new List<DetailPrototype>();
                foreach (DetailPrototype dp in terrain.terrainData.detailPrototypes)
                {
                    // Check if the prototype is a prefab and if it's null, or if it's a texture and it's null
                    if (dp.usePrototypeMesh)
                    {
                        if (dp.prototype != null) validDetails.Add(dp);
                    }
                    else
                    {
                        if (dp.prototypeTexture != null) validDetails.Add(dp);
                    }
                }

                int missingDetailsCount = terrain.terrainData.detailPrototypes.Length - validDetails.Count;
                terrain.terrainData.detailPrototypes = validDetails.ToArray();

                totalTreesRemoved += count;
                Debug.Log($"Removed {count} tree instances, {missingCount} missing tree prototypes, and {missingDetailsCount} missing detail prototypes from {obj.name}.");
                
                // 🔹 Force a refresh of the terrain to update visuals
                terrain.Flush();
                EditorUtility.SetDirty(terrain.terrainData);
            }
        }

        if (terrainCount > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"Successfully removed {totalTreesRemoved} trees from {terrainCount} terrains.");
            EditorUtility.DisplayDialog("Trees Removed", $"Successfully removed {totalTreesRemoved} tree instances from {terrainCount} selected terrains.", "OK");
        }
        else
        {
            Debug.LogWarning("No Terrain components found on selected objects.");
            EditorUtility.DisplayDialog("Warning", "No Terrain components found on selected objects.", "OK");
        }
    }
}
