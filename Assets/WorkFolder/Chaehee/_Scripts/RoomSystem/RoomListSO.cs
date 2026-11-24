using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RoomListSO", menuName = "Scriptable Objects/RoomListSO")]
public class RoomListSO : ScriptableObject
{
    [SerializeField] private List<RoomDataSO> rooms;
}
