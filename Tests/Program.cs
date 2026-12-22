using System;
using System.Collections.Generic;
using HologramAligner;
using VRageMath;

internal static class Program
{
    private static int _checks, _failed;

    private static void Check(bool ok, string what)
    {
        _checks++;
        if (ok) return;
        if (_failed++ < 10) Console.WriteLine("FAILED: " + what);
    }

    /// <summary>Where the game displays a block, in projector space.</summary>
    private static Vector3I Place(Vector3I block, Vector3I offset, Vector3I rotation, int step)
    {
        return Vector3I.Round(Vector3.TransformNormal((Vector3)block, HologramMath.ToMatrix(rotation, step))) - offset;
    }

    private static int Main()
    {
        Vector3I[] axes = { Vector3I.Right, Vector3I.Left, Vector3I.Up, Vector3I.Down, Vector3I.Forward, Vector3I.Backward };
        var pivot = new Vector3I(7, -3, 12);
        var probe = new Vector3I(9, 1, 5);

        foreach (int step in new[] { 90, 1 })
        {
            var orientations = new HashSet<string>();
            for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
            for (int z = -2; z <= 2; z++)
            {
                Vector3I start = new Vector3I(x, y, z) * (90 / step);
                Matrix m = HologramMath.ToMatrix(start, step);
                orientations.Add(Vector3I.Round(m.Right) + "" + Vector3I.Round(m.Up));

                foreach (Vector3I axis in axes)
                {
                    var offset = new Vector3I(2, -4, 6);
                    Vector3I startOffset = offset, rotation = start;
                    Vector3I pivotBefore = Place(pivot, offset, rotation, step);
                    Vector3I relative = Place(probe, offset, rotation, step) - pivotBefore;

                    Check(HologramMath.Rotate(ref offset, ref rotation, step, axis, pivot), "no limit expected");
                    Check(Place(pivot, offset, rotation, step) == pivotBefore, $"pivot moved {start} {axis}");

                    Vector3I expected = Vector3I.Round(Vector3.TransformNormal((Vector3)relative,
                        Matrix.CreateFromAxisAngle(axis, MathHelper.PiOver2)));
                    Check(Place(probe, offset, rotation, step) - pivotBefore == expected, $"wrong turn {start} {axis}");

                    int limit = 180 / step;
                    Check(rotation.AbsMax() <= limit, "slider range " + rotation);

                    // Back again
                    HologramMath.Rotate(ref offset, ref rotation, step, -axis, pivot);
                    Check(offset == startOffset, $"not reversible {start} {axis}");

                    // Full turn
                    for (int i = 0; i < 4; i++)
                        HologramMath.Rotate(ref offset, ref rotation, step, axis, pivot);
                    Check(offset == startOffset && Place(probe, offset, rotation, step) == Place(probe, startOffset, start, step),
                        $"full turn {start} {axis}");
                }
            }
            Check(orientations.Count == 24, "24 orientations expected, got " + orientations.Count);
        }

        // Moving goes in the direction of the view and stops at the limit.
        var o = new Vector3I(0, 0, 0);
        Check(HologramMath.Move(ref o, Vector3I.Forward) &&
              Place(probe, o, Vector3I.Zero, 90) == probe + Vector3I.Forward, "move forward");
        o = new Vector3I(50, 0, 0);
        Check(!HologramMath.Move(ref o, Vector3I.Left) && o.X == 50, "limit");

        // The three view axes are always different, also when looking diagonally.
        var random = new Random(1);
        for (int i = 0; i < 5000; i++)
        {
            Matrix view = Matrix.CreateFromYawPitchRoll((float)random.NextDouble() * 7f, (float)random.NextDouble() * 7f, (float)random.NextDouble() * 7f);
            HologramMath.GetViewAxes(view.Right, view.Up, view.Forward, out var r, out var u, out var f);
            Check(Vector3I.Abs(r) + Vector3I.Abs(u) + Vector3I.Abs(f) == Vector3I.One, "axes not unique");
        }

        // D / Page Down: the side facing the player moves to the right. W / Home: it moves up.
        Vector3 facing = Vector3.Backward;
        Check(Vector3I.Round(Vector3.TransformNormal(facing, Matrix.CreateFromAxisAngle(Vector3.Up, MathHelper.PiOver2))) == Vector3I.Right, "yaw direction");
        Check(Vector3I.Round(Vector3.TransformNormal(facing, Matrix.CreateFromAxisAngle(-Vector3.Right, MathHelper.PiOver2))) == Vector3I.Up, "pitch direction");

        Console.WriteLine($"{_checks} checks, {_failed} failed");
        return _failed == 0 ? 0 : 1;
    }
}
