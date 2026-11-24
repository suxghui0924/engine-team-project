using UnityEngine;

public interface IRoomNavigator
{
    public void MoveTo(RoomController destinationRoom, RoomArrivalKeySO destinationKey);
}
