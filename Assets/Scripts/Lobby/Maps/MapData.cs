using UnityEngine;

[CreateAssetMenu(fileName = "MapData", menuName = "Game/Map Data")]
public class MapData : ScriptableObject
{
    [SerializeField] private int mapId;
    [SerializeField] private string mapName;
    [SerializeField] private string sceneName;
    [SerializeField] private Sprite preview;

    [TextArea][SerializeField] private string description;

    public int MapId => mapId;
    public string MapName => mapName;
    public string SceneName => sceneName;
    public Sprite Preview => preview;

    public string Description => description;
}