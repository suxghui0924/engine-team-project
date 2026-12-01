using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class DustField : MonoBehaviour
    {
        private const int DustCount = 14;
        private const float HalfWidth = 8.5f;
        private const float HalfHeight = 3.9f;

        [SerializeField] private SpriteRenderer dustPrefab;

        private SpriteRenderer[] _dust;
        private Vector2[] _drift;
        private float[] _ages;
        private float[] _lives;

        private void Awake()
        {
            _dust = new SpriteRenderer[DustCount];
            _drift = new Vector2[DustCount];
            _ages = new float[DustCount];
            _lives = new float[DustCount];

            for (int i = 0; i < DustCount; i++)
            {
                _dust[i] = Instantiate(dustPrefab, transform);
                _dust[i].gameObject.SetActive(true);
                Respawn(i);
                _ages[i] = Random.value * _lives[i];
            }
        }

        private void Update()
        {
            for (int i = 0; i < DustCount; i++)
            {
                _ages[i] += Time.deltaTime;
                if (_ages[i] >= _lives[i])
                    Respawn(i);

                SpriteRenderer dust = _dust[i];
                dust.transform.position += (Vector3)(_drift[i] * Time.deltaTime);
                Color color = dust.color;
                color.a = Mathf.Sin(Mathf.PI * _ages[i] / _lives[i]) * .7f;
                dust.color = color;
            }
        }

        private void Respawn(int index)
        {
            _ages[index] = 0f;
            _lives[index] = Random.Range(4f, 8f);
            _drift[index] = Random.insideUnitCircle * .12f;

            Transform dust = _dust[index].transform;
            dust.position = new(Random.Range(-HalfWidth, HalfWidth), Random.Range(-HalfHeight, HalfHeight), 0f);
            dust.localScale = Vector3.one * Random.Range(.07f, .14f);
            dust.rotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }
}
