using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class RailFx : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer dash;
        [SerializeField] private int count = 150;
        [SerializeField] private float gap = .18f;
        [SerializeField] private float thick = .08f;

        private SpriteRenderer[] _dashes;

        private void Awake()
        {
            _dashes = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                _dashes[i] = Instantiate(dash, transform);
                _dashes[i].transform.localScale = new(gap * .6f, thick, 1f);
            }
        }

        public void Show(Vector2 from, Vector2 to)
        {
            Vector2 span = to - from;
            Vector2 dir = span.normalized;
            Quaternion turn = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            int used = Mathf.Min(count, Mathf.FloorToInt(span.magnitude / gap));

            for (int i = 0; i < count; i++)
            {
                _dashes[i].gameObject.SetActive(i < used);
                _dashes[i].transform.position = from + dir * (gap * i);
                _dashes[i].transform.rotation = turn;
            }
        }

        public void Hide()
        {
            foreach (SpriteRenderer piece in _dashes)
                piece.gameObject.SetActive(false);
        }
    }
}
