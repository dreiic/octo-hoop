using UnityEngine;

namespace OctoHook
{
    public sealed class Tentacle : MonoBehaviour
    {
        public LineRenderer outer;
        public LineRenderer ink;
        public Transform[] suckers = System.Array.Empty<Transform>();
        public LineRenderer underside;
        public Transform tip;
        const int Segments = 24;
        readonly Vector3[] points = new Vector3[Segments + 1];
        readonly Vector3[] accents = new Vector3[Segments + 1];
        Vector2 end;
        float length;
        bool wasLatched;

        public void Draw(Vector2 start, HookAnchor anchor, Vector2 velocity)
        {
            bool latched = anchor != null;
            if (latched)
            {
                end = anchor.Point;
                if (!wasLatched)
                    length = .38f;
                length = Mathf.MoveTowards(length, 1, Time.deltaTime * 16f);
            }
            else
            {
                length = Mathf.MoveTowards(length, 0, Time.deltaTime * 7);
                if (length <= 0)
                    end = start;
            }
            wasLatched = latched;
            bool shown = length > 0;
            if (ink != null)
                ink.enabled = shown;
            outer.enabled = shown;
            underside.enabled = shown;
            tip.gameObject.SetActive(latched && length >= .93f);
            foreach (var cup in suckers)
                cup.gameObject.SetActive(shown && length > .70f);
            if (!shown)
                return;

            Vector2 finish = Vector2.Lerp(start, end, length);
            float bow = Mathf.Min(Vector2.Distance(start, finish) * .15f, .42f);
            float recoil = latched ? Mathf.Sin(Time.time * 11) * .045f : (1 - length) * .33f;
            Vector2 bend = new(-velocity.x * .045f + recoil, -bow);
            for (int i = 0; i <= Segments; i++)
            {
                float t = (float)i / Segments;
                float middle = 4 * t * (1 - t);
                points[i] = Vector2.Lerp(start, finish, t) + bend * middle;
                accents[i] = points[i] - new Vector3(.025f, .055f, 0) * middle;
            }
            if (ink != null)
                ink.SetPositions(points);
            for (int i = 0; i < suckers.Length; i++)
            {
                int index = 4 + i * 2;
                suckers[i].position = accents[index] - new Vector3(0, .031f, 0);
                float size = Mathf.Lerp(.30f, .14f, (float)i / suckers.Length);
                suckers[i].localScale = new Vector3(size, size * .56f, 1);
            }
            outer.SetPositions(points);
            underside.SetPositions(accents);
            tip.position = finish;
        }
    }
}
