using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowCar : MonoBehaviour, ILateTickable
{
    #region VARIABLES
    [SerializeField] private Transform target;
    private Vector3 offset;
    #endregion

    #region ON START / STOP
    private void OnEnable()
    {
        offset = new Vector3(0, 6, -10);
        TickManager.Instance.RegisterLateTickable(this);
    }

    private void OnDisable()
    {
        TickManager.Instance.UnregisterLateTickable(this);
    }
    #endregion

    #region LATE TICK
    public void LateTick(float lateDeltaTime)
    {
        transform.position = target.position + offset;
    }
    #endregion
}
