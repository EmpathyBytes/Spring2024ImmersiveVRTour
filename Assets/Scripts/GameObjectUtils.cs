using UnityEngine;

public static class GameObjectUtils
{
    public static void GetComponentIfNull<T>(GameObject obj, ref T component)
        where T : Component
    {
        if (component != null)
            return;

        component = obj.GetComponent<T>();
    }

    public static void FindGameObjectIfNull(ref GameObject obj, string tag)
    {
        if (obj != null)
            return;

        obj = GameObject.FindWithTag(tag);
    }
}
