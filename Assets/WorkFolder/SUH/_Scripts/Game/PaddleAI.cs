using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class PaddleAI : MonoBehaviour
    {
        private const float Limit = 4.25f - .2f - .6f;

        [SerializeField] private PlayerBall ball;
        [SerializeField] private float side = 1f;
        [SerializeField] private float moveSpeed = 2.6f;

        private void Update()
        {
            bool incoming = ball.Active && ball.Heading.x * side > 0f;
            float target = incoming ? ball.transform.position.y : 0f;
            float y = Mathf.MoveTowards(transform.position.y, target, moveSpeed * Time.deltaTime);
            transform.position = new(transform.position.x, Mathf.Clamp(y, -Limit, Limit), 0f);
        }
    }
}
