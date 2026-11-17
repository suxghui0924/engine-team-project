using UnityEngine;

namespace WorkFolder.LSO._Scripts.InteractableObject.Lever
{
    [RequireComponent(typeof(Lever))]
    public class LeverTest : MonoBehaviour
    {
        private Lever _lever;

        private void Awake()
        {
            _lever = GetComponent<Lever>();
        }

        private void OnEnable()
        {
            _lever.OnValueChange += TestDebug;
        }

        
        private void OnDisable()
        {
            _lever.OnValueChange -= TestDebug;
        }
        
        private void TestDebug(bool value)
        {
            Debug.Log(value);   
        }
    }
}