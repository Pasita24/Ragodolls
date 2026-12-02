using UnityEngine;

public static class LabGeometry
{
    public static GameObject Primitive(Transform parent, string label, PrimitiveType shape, Vector3 position,
        Vector3 scale, Material material, bool solid = false)
    {
        var obj = GameObject.CreatePrimitive(shape);
        obj.name = label;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid)
        {
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            if (Application.isPlaying) Object.Destroy(collider);
            else Object.DestroyImmediate(collider);
        }
        return obj;
    }
}
