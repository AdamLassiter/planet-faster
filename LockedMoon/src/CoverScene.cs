using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>Shows what <see cref="Cover"/> works out, around the player only. It makes way for whatever is built, and nobody bumps into it.</summary>
class CoverScene : MonoBehaviour
{
    const int Far = 4; // squares around the player with small things, and with plants
    const int GreenFar = 7; // the same for plants, as the square of it
    const int MostPlants = 550;

    class Square
    {
        public int I, J, Shown = -1;
        public List<Cover.Item> Items;
        public GameObject Look;
        public readonly List<(Transform look, Cover.Kind kind)> Plants = new List<(Transform, Cover.Kind)>();
        public Vector3 Built; // changes when somebody builds there
        public bool Working, Green;
    }

    readonly Dictionary<(int, int), Square> _squares = new Dictionary<(int, int), Square>();
    readonly List<(int i, int j)> _order = new List<(int, int)>();
    readonly List<(Square square, Task<(List<Cover.Item> items, Dictionary<Cover.Look, Shapes.Shape> shapes, int shown)> task)> _work = new List<(Square, Task<(List<Cover.Item>, Dictionary<Cover.Look, Shapes.Shape>, int)>)>();
    readonly Dictionary<Cover.Kind, List<Transform>> _spare = new Dictionary<Cover.Kind, List<Transform>>();
    readonly Dictionary<Cover.Look, Material> _looks = new Dictionary<Cover.Look, Material>();
    readonly List<UnityEngine.Object> _own = new List<UnityEngine.Object>();
    readonly Collider[] _near = new Collider[512];
    readonly List<Bounds> _built = new List<Bounds>();
    (int i, int j) _at = (int.MinValue, 0);
    int _turn, _plants;
    float _much;
    bool _failed;

    public static void AddTo(Transform world, Material model, Material stone)
    {
        float much = Mathf.Clamp01(Plugin.GroundCover.Value);
        if (much <= 0) return;
        var all = new GameObject("LockedMoon ground cover").AddComponent<CoverScene>();
        all.transform.SetParent(world, false);
        all._much = much;
        all.MakeLooks(model, stone);
        for (int i = -Far; i <= Far; i++) for (int j = -Far; j <= Far; j++) if (i * i + j * j <= (Far + 0.3) * (Far + 0.3)) all._order.Add((i, j));
        all._order.Sort((a, b) => (a.i * a.i + a.j * a.j).CompareTo(b.i * b.i + b.j * b.j));
    }

    void MakeLooks(Material model, Material stone)
    {
        Material Keep(Cover.Look look, Material made) { _own.Add(made); return _looks[look] = made; }
        Keep(Cover.Look.Stone, new Material(stone)).SetColor("_BaseColor", new Color(0.8f, 0.78f, 0.76f));
        Keep(Cover.Look.Dark, Sleeper.Plainly(model, new Color(0.05f, 0.045f, 0.05f), 0.85f));
        Keep(Cover.Look.Sulfur, Sleeper.Plainly(model, new Color(0.56f, 0.48f, 0.2f), 0.2f));
        Keep(Cover.Look.Frost, Sleeper.Plainly(model, new Color(0.82f, 0.9f, 0.98f), 0.7f));
        Keep(Cover.Look.Dry, Sleeper.Plainly(model, new Color(0.36f, 0.3f, 0.24f), 0.1f));
        Keep(Cover.Look.Water, Sleeper.Plainly(model, new Color(0.05f, 0.075f, 0.09f), 0.97f));
        Keep(Cover.Look.Glow, AliveScene.Shining()).color = new Color(0.3f, 0.85f, 0.8f, 0.85f);
    }

    void OnDestroy()
    {
        foreach (var square in _squares.Values) Forget(square);
        foreach (var each in _own) if (each != null) Destroy(each);
    }

    void Update()
    {
        if (_failed) return;
        try { Watch(); }
        catch (Exception e) { _failed = true; Plugin.Log.LogError($"The ground cover failed. {e}"); }
    }

    void Watch()
    {
        double index = Sleeper.Index;
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        if (index < 0 || player == null) return;
        var at = player.transform.position;
        var here = ((int)Math.Floor((at.z - Ground.CentreZ) / Cover.Tile), (int)Math.Floor((at.x - Ground.CentreX) / Cover.Tile));
        if (here != _at) { _at = here; Leave(); }
        if (_looks.TryGetValue(Cover.Look.Glow, out var glow)) glow.color = new Color(0.3f, 0.85f, 0.8f, 0.62f + 0.22f * Mathf.Sin(Time.time * 0.6f));

        // What has been worked out is shown, one square a frame.
        for (int k = 0; k < _work.Count; k++)
        {
            var (square, task) = _work[k];
            if (!task.IsCompleted) continue;
            _work.RemoveAt(k);
            square.Working = false;
            if (task.IsFaulted) throw task.Exception.InnerException ?? task.Exception;
            if (_squares.TryGetValue((square.I, square.J), out var still) && still == square) Show(square, task.Result.items, task.Result.shapes, task.Result.shown, index);
            break;
        }
        // The nearest one that is missing.
        if (_work.Count < 2)
            foreach (var (i, j) in _order)
            {
                var key = (_at.i + i, _at.j + j);
                if (_squares.ContainsKey(key)) continue;
                var square = _squares[key] = new Square { I = key.Item1, J = key.Item2 };
                square.Built = Look(square);
                Begin(square, index);
                break;
            }
        // And one that is there is looked at again.
        _turn = (_turn + 1) % _order.Count;
        if (_squares.TryGetValue((_at.i + _order[_turn].i, _at.j + _order[_turn].j), out var old) && !old.Working && old.Items != null)
        {
            var built = Look(old);
            if (built != old.Built || Count(old.Items, index) != old.Shown) { old.Built = built; Begin(old, index); }
            else Green(old, index);
        }
    }

    static int Count(List<Cover.Item> items, double index) { int n = 0; foreach (var item in items) if (item.There(index)) n++; return n; }

    /// <summary>Works a square out on another thread.</summary>
    void Begin(Square square, double index)
    {
        square.Working = true;
        var before = square.Items;
        var built = _built.ToArray();
        float much = _much;
        int i = square.I, j = square.J;
        _work.Add((square, Task.Run(() =>
        {
            var items = before;
            if (items == null)
            {
                items = Cover.Of(i, j);
                items.RemoveAll(item => (item.Seed % 100 + 0.5f) / 100 > much);
            }
            var free = built.Length == 0 ? items : items.FindAll(item => !Under(built, item));
            return (items, Cover.Merge(free, index), Count(items, index));
        })));
    }

    static bool Under(Bounds[] built, Cover.Item item)
    {
        foreach (var b in built) if (item.X > b.min.x - 0.5 && item.X < b.max.x + 0.5 && item.Z > b.min.z - 0.5 && item.Z < b.max.z + 0.5 && item.Y > b.min.y - 6 && item.Y < b.max.y + 1) return true;
        return false;
    }

    /// <summary>Finds what players have built in a square.</summary>
    Vector3 Look(Square square)
    {
        _built.Clear();
        double x = Ground.CentreX + (square.J + 0.5) * Cover.Tile, z = Ground.CentreZ + (square.I + 0.5) * Cover.Tile;
        var middle = new Vector3((float)x, (float)Edits.Height(x, z), (float)z);
        int n = Physics.OverlapBoxNonAlloc(middle, new Vector3((float)Cover.Tile / 2 + 1, 18, (float)Cover.Tile / 2 + 1), _near, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        var sum = Vector3.zero;
        for (int i = 0; i < n; i++)
        {
            if (_near[i] is TerrainCollider || _near[i].GetComponentInParent<ConstructibleProxy>() == null) continue;
            _built.Add(_near[i].bounds);
            sum += _near[i].bounds.center - middle + Vector3.one;
        }
        return new Vector3(Mathf.Round(sum.x), Mathf.Round(sum.y), Mathf.Round(sum.z)); // so that a door that moves doesn't matter much
    }

    void Show(Square square, List<Cover.Item> items, Dictionary<Cover.Look, Shapes.Shape> shapes, int shown, double index)
    {
        square.Items = items;
        square.Shown = shown;
        Clear(square);
        square.Look = new GameObject("Square");
        square.Look.transform.SetParent(transform, false);
        foreach (var pair in shapes)
        {
            var shape = pair.Value;
            var points = new Vector3[shape.Points.Length / 3];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(shape.Points[i * 3], shape.Points[i * 3 + 1], shape.Points[i * 3 + 2]);
            var uv = new Vector2[points.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(points[i].x + points[i].y * 0.6f, points[i].z + points[i].y * 0.6f) / 1.5f;
            var mesh = new Mesh { name = "Cover", indexFormat = points.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = points, uv = uv, triangles = shape.Triangles };
            mesh.RecalculateNormals();
            if (pair.Key == Cover.Look.Glow) AliveScene.Shade(mesh); else mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var one = new GameObject(pair.Key.ToString());
            one.transform.SetParent(square.Look.transform, false);
            one.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = one.AddComponent<MeshRenderer>();
            look.sharedMaterial = _looks[pair.Key];
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        square.Green = false;
        Look(square);
        Green(square, index);
    }

    /// <summary>The plants of a square, while it is near enough.</summary>
    void Green(Square square, double index)
    {
        int di = square.I - _at.i, dj = square.J - _at.j;
        bool near = di * di + dj * dj <= GreenFar;
        if (near == square.Green && !near) return;
        if (!near) { Return(square); square.Green = false; return; }
        if (square.Green) // they only grow
        {
            int k = 0;
            foreach (var item in square.Items) if (item.Kind >= Cover.FirstPlant && item.There(index) && k < square.Plants.Count && square.Plants[k].kind == item.Kind) square.Plants[k++].look.localScale = Vector3.one * Size(item, index);
            return;
        }
        square.Green = true;
        var built = _built.ToArray();
        foreach (var item in square.Items)
        {
            if (item.Kind < Cover.FirstPlant || !item.There(index) || _plants >= MostPlants || Under(built, item)) continue;
            Transform one;
            if (_spare.TryGetValue(item.Kind, out var spare) && spare.Count > 0) { one = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); one.gameObject.SetActive(true); }
            else
            {
                one = NatureScene.Take(Cover.Model(item.Kind), transform);
                if (one == null) continue;
                foreach (var renderer in one.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            one.SetPositionAndRotation(new Vector3((float)item.X, (float)item.Y - 0.04f, (float)item.Z), Quaternion.FromToRotation(Vector3.up, new Vector3(-0.6f * (float)item.SlopeX, 1, -0.6f * (float)item.SlopeZ)) * Quaternion.Euler(0, (float)item.Turn, 0));
            one.localScale = Vector3.one * Size(item, index);
            square.Plants.Add((one, item.Kind));
            _plants++;
        }
    }

    static float Size(Cover.Item item, double index) => (float)(item.Size * Math.Max(0.15, LockedMoon.Plants.Grown(item.From, index)));

    void Return(Square square)
    {
        foreach (var (look, kind) in square.Plants)
        {
            _plants--;
            if (look == null) continue;
            look.gameObject.SetActive(false);
            if (!_spare.TryGetValue(kind, out var spare)) _spare[kind] = spare = new List<Transform>();
            spare.Add(look);
        }
        square.Plants.Clear();
    }

    void Clear(Square square)
    {
        Return(square);
        if (square.Look == null) return;
        foreach (var filter in square.Look.GetComponentsInChildren<MeshFilter>()) Destroy(filter.sharedMesh);
        Destroy(square.Look);
        square.Look = null;
    }

    void Forget(Square square) { Clear(square); square.Items = null; }

    void Leave()
    {
        var gone = new List<(int, int)>();
        foreach (var pair in _squares)
        {
            int di = pair.Key.Item1 - _at.i, dj = pair.Key.Item2 - _at.j;
            if (di * di + dj * dj > (Far + 1.5) * (Far + 1.5)) gone.Add(pair.Key);
        }
        foreach (var key in gone) { Forget(_squares[key]); _squares.Remove(key); }
    }
}
