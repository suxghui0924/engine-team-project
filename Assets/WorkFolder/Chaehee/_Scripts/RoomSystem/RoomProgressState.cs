using UnityEngine;
using UnityEngine.Serialization;


public class RoomProgressState : MonoBehaviour
{
    [FormerlySerializedAs("roomData")] [SerializeField] private RoomDataSO roomDataSo;

    private int RoomID => roomDataSo.Id;
    
    

    
   
}
