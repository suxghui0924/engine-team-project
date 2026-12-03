using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class BurstFx : MonoBehaviour
    {
        private const int SquareCount = 56;
        private const int LineCount = 30;
        private const float SquareLife = 1.1f;
        private const float LineLife = .55f;

        private static readonly Color[] Blues =
        {
            new(0f, .2f, 1f, 1f),
            new(.09f, .58f, .93f, 1f),
            new(.05f, .38f, 1f, 1f)
        };

        [SerializeField] private SpriteRenderer squarePrefab;
        [SerializeField] private SpriteRenderer linePrefab;

        private SpriteRenderer[] _squares;
        private SpriteRenderer[] _lines;
        private Vector2[] _squareDir;
        private float[] _squareSpin;
        private Vector2[] _lineDir;
        private float _age = -1f;

        private void Awake()
        {
            _squares = new SpriteRenderer[SquareCount];
            _squareDir = new Vector2[SquareCount];
            _squareSpin = new float[SquareCount];
            _lines = new SpriteRenderer[LineCount];
            _lineDir = new Vector2[LineCount];

            for (int i = 0; i < SquareCount; i++)
            {
                _squares[i] = Instantiate(squarePrefab, transform);
                _squares[i].color = Blues[i % Blues.Length];
            }

            for (int i = 0; i < LineCount; i++)
                _lines[i] = Instantiate(linePrefab, transform);
        }

        private void Update()
        {
            if (_age < 0f)
                return;

            _age += Time.deltaTime;
            float squareRate = _age / SquareLife;
            float lineRate = _age / LineLife;

            for (int i = 0; i < SquareCount; i++)
            {
                Transform square = _squares[i].transform;
                square.position += (Vector3)(_squareDir[i] * (Mathf.Lerp(1f, .15f, squareRate) * Time.deltaTime));
                square.Rotate(0f, 0f, _squareSpin[i] * Time.deltaTime);
                _squares[i].gameObject.SetActive(squareRate < 1f);
            }

            for (int i = 0; i < LineCount; i++)
            {
                _lines[i].transform.position += (Vector3)(_lineDir[i] * Time.deltaTime);
                _lines[i].gameObject.SetActive(lineRate < 1f);
            }

            if (squareRate >= 1f)
                _age = -1f;
        }

        public void Play(Vector2 center) => Play(center, 1f);

        public void PlayBody(Vector2 center) => Play(center, .25f);

        private void Play(Vector2 center, float scale)
        {
            _age = 0f;

            for (int i = 0; i < SquareCount; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                _squareDir[i] = dir * (Random.Range(3f, 11f) * scale);
                _squareSpin[i] = Random.Range(-240f, 240f);

                Transform square = _squares[i].transform;
                square.position = center + dir * (Random.Range(0f, .8f) * scale);
                square.localScale = Vector3.one * (Random.Range(.35f, 1.5f) * scale);
                square.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
                _squares[i].gameObject.SetActive(true);
            }

            for (int i = 0; i < LineCount; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                _lineDir[i] = dir * (Random.Range(10f, 20f) * scale);

                Transform line = _lines[i].transform;
                line.position = center + dir * (Random.Range(.2f, 1f) * scale);
                line.localScale = new(Random.Range(.8f, 2.4f) * scale, .04f * scale, 1f);
                line.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                _lines[i].gameObject.SetActive(true);
            }
        }
    }
}
