using System.Collections.Generic;
using UnityEngine;
using FilledHandler = System.Action;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.InteractableObject.Storage
{
    public sealed class Storage : MonoBehaviour
    {
        [SerializeField] private int capacity = 1;
        [SerializeField] private GameObject door;

        private readonly HashSet<EnemyBase> _stored = new();
        private int _count;
        private bool _doorActive;

        public event FilledHandler Filled;

        public int Count => _count;

        private void Awake() => _doorActive = door.activeSelf;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_count >= capacity || other.GetComponentInParent<EnemyBase>() is not EnemyBase body ||
                body.IsPossessed || !body.gameObject.activeInHierarchy || !_stored.Add(body))
                return;

            _count++;
            body.Die();
            if (_count < capacity)
                return;

            door.SetActive(false);
            Filled?.Invoke();
        }

        public void ResetStorage()
        {
            _count = 0;
            _stored.Clear();
            door.SetActive(_doorActive);
        }
    }
}
