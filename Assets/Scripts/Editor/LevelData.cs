using UnityEngine;

// Estructura del archivo _Project/LevelData/level01_silk_garden.json, exportado desde el escenario.
// Solo la usa el montador de la escena. Coordenadas en unidades de Unity (1 unidad = 16 px).
[System.Serializable]
public class LevelData
{
    public float width;
    public float height;
    public LayerInfo[] layers;
    public PointList[] terrain;
    public PointList[] oneWay;
    public TrampolineInfo[] trampolines;
    public RectInfo[] killZones;
    public Vector2[] checkpoints;
    public RectInfo goal;
    public Vector2 spawn;
    public int flowerOrder;
    public int playerOrder;
}

[System.Serializable]
public class LayerInfo
{
    public string file;
    public int order;
    public float parallax;
}

[System.Serializable]
public class PointList
{
    public Vector2[] points;
}

[System.Serializable]
public class RectInfo
{
    public float x;
    public float y;
    public float w;
    public float h;

    public Vector2 Center => new Vector2(x + w / 2f, y + h / 2f);
    public Vector2 Size => new Vector2(w, h);
}

[System.Serializable]
public class TrampolineInfo
{
    public string sprite;
    public Vector2 pos;
    public RectInfo top;
    public float bounce;
}
