
using UnityEngine;

public class State
{
    public Transform parent;
    public Vector3 position;
    public float radius;

    public State()
    {
        parent = null;
        position = Vector3.zero;
        radius = 0;
    }

    public State(State s)
    {
        parent = s.parent;
        position = s.position;
        radius = s.radius;
    }
}
