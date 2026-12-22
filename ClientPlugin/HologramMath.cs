using System;
using VRageMath;

namespace HologramAligner
{
    /// <summary>
    /// Rotation and offset arithmetic of the projector. Everything is in the local space of the
    /// projector block and has no dependency on a running game, so it can be tested alone.
    /// </summary>
    public static class HologramMath
    {
        public const int MaxOffset = 50; // Same limit as the sliders in the terminal

        /// <summary>Same formula as MyProjectorBase.ProjectionRotationQuaternion.</summary>
        public static Matrix ToMatrix(Vector3I rotation, int stepDeg)
        {
            Vector3 angles = rotation * MathHelper.ToRadians(stepDeg);
            return Matrix.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(angles.X, angles.Y, angles.Z));
        }

        /// <summary>
        /// Finds the projector setting closest to the orientation, among all multiples of 90 degrees.
        /// Many settings give the same orientation, the one with the smallest angles is returned.
        /// </summary>
        public static Vector3I FromMatrix(Matrix orientation, int stepDeg)
        {
            int quarter = 90 / stepDeg;
            Vector3I best = Vector3I.Zero;
            float bestScore = float.MinValue;
            for (int x = -1; x <= 2; x++)
            for (int y = -1; y <= 2; y++)
            for (int z = -1; z <= 2; z++)
            {
                var candidate = new Vector3I(x, y, z) * quarter;
                Matrix m = ToMatrix(candidate, stepDeg);
                float score = Vector3.Dot(m.Right, orientation.Right) +
                              Vector3.Dot(m.Up, orientation.Up) +
                              Vector3.Dot(m.Backward, orientation.Backward) -
                              0.001f * (Math.Abs(x) + Math.Abs(y) + Math.Abs(z));
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best;
        }

        /// <summary>
        /// Rotates by 90 degrees and corrects the offset, so that the pivot block stays in place.
        /// The game itself rotates around the first block of the blueprint, which is often at the edge.
        /// </summary>
        /// <param name="axis">Unit axis in projector space, clockwise if seen along the axis</param>
        /// <param name="pivot">Pivot block relative to the block the game rotates around</param>
        /// <returns>False if the offset had to be limited, so the hologram has moved</returns>
        public static bool Rotate(ref Vector3I offset, ref Vector3I rotation, int stepDeg, Vector3I axis, Vector3I pivot)
        {
            Matrix before = ToMatrix(rotation, stepDeg);
            Matrix wanted = before * Matrix.CreateFromAxisAngle(axis, MathHelper.PiOver2);
            rotation = FromMatrix(wanted, stepDeg);
            Matrix after = ToMatrix(rotation, stepDeg);

            // A block is displayed at: block * rotation - offset
            Vector3 shift = Vector3.TransformNormal((Vector3)pivot, after) -
                            Vector3.TransformNormal((Vector3)pivot, before);
            return Limit(offset + Vector3I.Round(shift), out offset);
        }

        /// <summary>Moves the hologram by a number of blocks. Returns false at the limit.</summary>
        public static bool Move(ref Vector3I offset, Vector3I direction)
        {
            return Limit(offset - direction, out offset);
        }

        private static bool Limit(Vector3I wanted, out Vector3I limited)
        {
            limited = Vector3I.Clamp(wanted, new Vector3I(-MaxOffset), new Vector3I(MaxOffset));
            return limited == wanted;
        }

        /// <summary>
        /// Assigns the view directions to the block axes, in the same order as the game does for
        /// the rotation of blocks. All vectors are in projector space.
        /// </summary>
        public static void GetViewAxes(Vector3 viewRight, Vector3 viewUp, Vector3 viewForward,
            out Vector3I right, out Vector3I up, out Vector3I forward)
        {
            var free = new Vector3(1f);
            right = TakeAxis(viewRight, ref free);
            up = TakeAxis(viewUp, ref free);
            forward = TakeAxis(viewForward, ref free);
        }

        public static Vector3I ClosestAxis(Vector3 direction)
        {
            var free = new Vector3(1f);
            return TakeAxis(direction, ref free);
        }

        private static Vector3I TakeAxis(Vector3 direction, ref Vector3 free)
        {
            int best = -1;
            for (int i = 0; i < 3; i++)
            {
                if (free.GetDim(i) > 0f &&
                    (best < 0 || Math.Abs(direction.GetDim(i)) > Math.Abs(direction.GetDim(best))))
                    best = i;
            }

            free.SetDim(best, 0f);
            Vector3I axis = Vector3I.Zero;
            axis[best] = direction.GetDim(best) < 0f ? -1 : 1;
            return axis;
        }
    }
}
