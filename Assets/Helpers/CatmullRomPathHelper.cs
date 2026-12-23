/*
Github: https://github.com/NamPhuThuy/UP-AnimateWithScripts
*/

using UnityEngine;

namespace NamPhuThuy.AnimateWithScripts
{
    /// <summary>
    /// Catmull-Rom curve through a start point and a list of sampled points, walked at constant speed.
    /// The curve starts at the start point, passes every point and ends exactly on the last one.
    /// Point 0 is the start point, point i (i &gt; 0) is path[i - 1]; segment i joins point i and point i + 1.
    /// Before the first point the control point is point 1; after the last point it mirrors the last segment.
    /// </summary>
    public static class CatmullRomPathHelper
    {
        // Samples per segment in the length table
        public const int SAMPLES_PER_SEGMENT = 10;

        /// <summary>Length the table needs for a path of <paramref name="pathPointCount"/> points (start point not counted).</summary>
        public static int GetLengthTableSize(int pathPointCount)
        {
            return pathPointCount * SAMPLES_PER_SEGMENT + 1;
        }

        /// <summary>
        /// Fills <paramref name="lengths"/>: lengths[k] is the curve length from the start point to sample k.
        /// Samples are spread evenly over the segments. Call it once after the path is filled.
        /// </summary>
        public static void FillLengthTable(Vector3 start, Vector3[] path, float[] lengths)
        {
            int sampleCount = lengths.Length - 1;
            Vector3 previous = start;
            lengths[0] = 0f;
            for (int k = 1; k <= sampleCount; k++)
            {
                Vector3 point = EvaluateEven(start, path, (float)k / sampleCount);
                lengths[k] = lengths[k - 1] + Vector3.Distance(previous, point);
                previous = point;
            }
        }

        /// <summary>Point at <paramref name="percent"/> (0..1) of the curve length.</summary>
        public static Vector3 Evaluate(Vector3 start, Vector3[] path, float[] lengths, float percent)
        {
            int sampleCount = lengths.Length - 1;
            float targetLength = Mathf.Clamp01(percent) * lengths[sampleCount];

            int k = 1;
            while (k < sampleCount && lengths[k] < targetLength)
            {
                k++;
            }

            float sampleLength = lengths[k] - lengths[k - 1];
            float fraction = sampleLength > 0f ? (targetLength - lengths[k - 1]) / sampleLength : 0f;
            return EvaluateEven(start, path, (k - 1 + fraction) / sampleCount);
        }

        /// <summary>Point at <paramref name="t"/> (0..1) where every segment gets the same share of t.</summary>
        private static Vector3 EvaluateEven(Vector3 start, Vector3[] path, float t)
        {
            int segmentCount = path.Length;
            float scaled = Mathf.Clamp01(t) * segmentCount;
            int segment = Mathf.Min((int)scaled, segmentCount - 1);
            float u = scaled - segment;

            Vector3 p1 = GetPoint(start, path, segment);
            Vector3 p2 = GetPoint(start, path, segment + 1);
            Vector3 p0 = segment == 0 ? p2 : GetPoint(start, path, segment - 1);
            Vector3 p3 = segment + 2 <= segmentCount ? GetPoint(start, path, segment + 2) : p2 + (p2 - p1);

            float uu = u * u;
            float uuu = uu * u;
            return 0.5f * (2f * p1
                           + (p2 - p0) * u
                           + (2f * p0 - 5f * p1 + 4f * p2 - p3) * uu
                           + (3f * p1 - p0 - 3f * p2 + p3) * uuu);
        }

        private static Vector3 GetPoint(Vector3 start, Vector3[] path, int index)
        {
            return index == 0 ? start : path[index - 1];
        }
    }
}
