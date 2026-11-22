using OurLiberty.Core;
using UnityEngine;

namespace OurLiberty.AI
{
    // Harmless background walker (royalist rounds, passers-by): straight lines between points, no NavMesh.
    public class PatrolWalker : MonoBehaviour
    {
        [SerializeField] private CharacterSprite sprite;
        [SerializeField] private Transform[] points;
        [SerializeField, Min(0f)] private float speed = 1.3f;
        [SerializeField, Min(0f)] private float waitSeconds = 2f;

        private int index;
        private float waitEnd;

        private void Update()
        {
            if (points.Length < 2 || Time.time < waitEnd)
            {
                sprite.SetVelocity(Vector3.zero, false);
                return;
            }
            Vector3 target = points[index].position;
            Vector3 next = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            sprite.SetVelocity((next - transform.position) / Mathf.Max(Time.deltaTime, 0.0001f), false);
            transform.position = next;
            if (next == target)
            {
                index = (index + 1) % points.Length;
                waitEnd = Time.time + waitSeconds;
            }
        }
    }
}
