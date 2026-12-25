using UnityEngine;

namespace ApexFormula
{
    /// <summary>
    /// Closed 3D Catmull-Rom track spline with smooth elevation, corner banking,
    /// arc-length parameterization, curvature-derived speed limits, and optimal racing line.
    /// </summary>
    public class TrackSpline
    {
        public float HalfWidth { get; }
        public float TotalLength { get; private set; }
        public int SampleCount => points.Length;

        private readonly Vector3[] points;
        private readonly Vector3[] tangents;
        private readonly Vector3[] rights;
        private readonly Vector3[] ups;
        private readonly float[] bankDegs;
        private readonly float[] cumLen;
        private readonly float[] signedCurv;
        private readonly float[] racingLineLat;

        public TrackSpline(CircuitDef def, int samplesPerSegment = 28)
        {
            HalfWidth = def.HalfWidth;
            Vector3[] cp = def.ControlPoints;
            float[] banks = def.BankAnglesDeg;
            int n = cp.Length;
            int total = n * samplesPerSegment;

            points = new Vector3[total];
            tangents = new Vector3[total];
            rights = new Vector3[total];
            ups = new Vector3[total];
            bankDegs = new float[total];
            cumLen = new float[total + 1];
            signedCurv = new float[total];
            racingLineLat = new float[total];

            for (int seg = 0; seg < n; seg++)
            {
                Vector3 p0 = cp[(seg - 1 + n) % n];
                Vector3 p1 = cp[seg];
                Vector3 p2 = cp[(seg + 1) % n];
                Vector3 p3 = cp[(seg + 2) % n];

                float b1 = banks != null && banks.Length == n ? banks[seg] : 0f;
                float b2 = banks != null && banks.Length == n ? banks[(seg + 1) % n] : 0f;

                for (int j = 0; j < samplesPerSegment; j++)
                {
                    float t = j / (float)samplesPerSegment;
                    int idx = seg * samplesPerSegment + j;
                    points[idx] = CatmullRom(p0, p1, p2, p3, t);
                    bankDegs[idx] = Mathf.Lerp(b1, b2, Mathf.SmoothStep(0f, 1f, t));
                }
            }

            // Compute arc length & orthonormal banked frames
            cumLen[0] = 0f;
            for (int i = 0; i < total; i++)
            {
                int prev = (i - 1 + total) % total;
                int next = (i + 1) % total;
                Vector3 fwd = (points[next] - points[prev]).normalized;
                tangents[i] = fwd;

                Vector3 flatRight = Vector3.Cross(Vector3.up, fwd).normalized;
                Quaternion bankRot = Quaternion.AngleAxis(bankDegs[i], fwd);
                rights[i] = (bankRot * flatRight).normalized;
                ups[i] = Vector3.Cross(fwd, rights[i]).normalized;

                cumLen[i + 1] = cumLen[i] + Vector3.Distance(points[i], points[next]);
            }
            TotalLength = cumLen[total];

            // Compute signed horizontal curvature (rad/m) and ideal apex-kissing racing line
            for (int i = 0; i < total; i++)
            {
                int prev = (i - 2 + total) % total;
                int next = (i + 2) % total;
                Vector3 t0 = new Vector3(tangents[prev].x, 0f, tangents[prev].z).normalized;
                Vector3 t1 = new Vector3(tangents[next].x, 0f, tangents[next].z).normalized;
                float crossY = t0.x * t1.z - t0.z * t1.x; // >0 turns left, <0 turns right
                float dot = Mathf.Clamp(Vector3.Dot(t0, t1), -1f, 1f);
                float angle = Mathf.Acos(dot) * (crossY >= 0f ? -1f : 1f);
                float dist = Mathf.Max(0.5f, Vector3.Distance(points[prev], points[next]));
                signedCurv[i] = angle / dist;
            }

            // Smooth ideal racing line: outside -> apex -> outside
            for (int i = 0; i < total; i++)
            {
                float cHere = signedCurv[i];
                float cAhead = signedCurv[(i + 6) % total];
                float cBehind = signedCurv[(i - 6 + total) % total];
                // Positive curvature = turning right -> apex is positive lateral (+HalfWidth * 0.62)
                float rawLat = Mathf.Clamp((cHere * 1.4f - (cAhead + cBehind) * 0.35f) * 95f, -0.68f, 0.68f);
                racingLineLat[i] = rawLat * HalfWidth;
            }
        }

        public float WrapDist(float s)
        {
            if (TotalLength <= 0.001f) return 0f;
            float r = s % TotalLength;
            return r < 0f ? r + TotalLength : r;
        }

        public int IndexAt(float s, out float frac)
        {
            float d = WrapDist(s);
            int lo = 0, hi = points.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (cumLen[mid] <= d) lo = mid;
                else hi = mid - 1;
            }
            float segLen = Mathf.Max(0.0001f, cumLen[lo + 1] - cumLen[lo]);
            frac = Mathf.Clamp01((d - cumLen[lo]) / segLen);
            return lo;
        }

        public Vector3 PosAt(float s, float lateral = 0f, float heightOffset = 0f)
        {
            int i = IndexAt(s, out float f);
            int next = (i + 1) % points.Length;
            Vector3 p = Vector3.Lerp(points[i], points[next], f);
            Vector3 r = Vector3.Slerp(rights[i], rights[next], f).normalized;
            Vector3 u = Vector3.Slerp(ups[i], ups[next], f).normalized;
            return p + r * lateral + u * heightOffset;
        }

        public Vector3 ForwardAt(float s)
        {
            int i = IndexAt(s, out float f);
            return Vector3.Slerp(tangents[i], tangents[(i + 1) % points.Length], f).normalized;
        }

        public Vector3 RightAt(float s)
        {
            int i = IndexAt(s, out float f);
            return Vector3.Slerp(rights[i], rights[(i + 1) % points.Length], f).normalized;
        }

        public Vector3 UpAt(float s)
        {
            int i = IndexAt(s, out float f);
            return Vector3.Slerp(ups[i], ups[(i + 1) % points.Length], f).normalized;
        }

        public float SignedCurvatureAt(float s)
        {
            int i = IndexAt(s, out float f);
            return Mathf.Lerp(signedCurv[i], signedCurv[(i + 1) % points.Length], f);
        }

        public float CurvatureAt(float s) => Mathf.Abs(SignedCurvatureAt(s));

        public float IdealLateralAt(float s)
        {
            int i = IndexAt(s, out float f);
            return Mathf.Lerp(racingLineLat[i], racingLineLat[(i + 1) % points.Length], f);
        }

        /// <summary>
        /// Physically-grounded corner speed ceiling (m/s) given lateral grip & aero downforce.
        /// </summary>
        public float SpeedLimitAt(float s, float grip = 1f)
        {
            float k = CurvatureAt(s);
            if (k < 0.0022f) return 108f; // ~388 km/h ceiling on straights
            // F1 cornering lateral accel scales up to ~3.8G with aero downforce
            float latAccel = 34.5f * Mathf.Clamp(grip, 0.55f, 1.25f);
            float v = Mathf.Sqrt(latAccel / Mathf.Max(0.0022f, k));
            return Mathf.Clamp(v, 28f, 108f);
        }

        /// <summary>
        /// Looks ahead over [s, s + window] to return the minimum upcoming corner speed limit.
        /// </summary>
        public float MinSpeedLimitAhead(float s, float windowMeters, float grip, out float distToApex)
        {
            float minV = 108f;
            distToApex = windowMeters;
            const int Steps = 12;
            for (int k = 1; k <= Steps; k++)
            {
                float d = (k / (float)Steps) * windowMeters;
                float v = SpeedLimitAt(s + d, grip);
                if (v < minV)
                {
                    minV = v;
                    distToApex = d;
                }
            }
            return minV;
        }

        public Vector3 GetSamplePoint(int index) => points[(index % points.Length + points.Length) % points.Length];

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }
    }
}
