using Unity.Entities;
using UnityEngine;

public sealed class EventsOverlay : MonoBehaviour
{
    World _world;
    EntityQuery _scores;
    GUIStyle _style;
    string _text = string.Empty;

    void Update()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
            return;
        if (_world != world)
        {
            _world = world;
            _scores = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<Score>());
        }
        if (_scores.CalculateEntityCount() != 1)
            return;
        _scores.CompleteDependency();
        var score = _scores.GetSingleton<Score>();
        _text = "Cues " + score.Strikes + "   Hurt requests " + score.Hurts + "   Sparks " + score.Sparks;
    }

    void OnGUI()
    {
        _style ??= new GUIStyle(GUI.skin.label) { fontSize = 22, normal = { textColor = Color.white } };
        GUI.Label(new Rect(16, 12, 900, 40), _text, _style);
    }
}
