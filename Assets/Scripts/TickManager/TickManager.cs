using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TickManager : MonoBehaviour
{
    #region VARIABLES
    private List<ITickable> tickables;
    private List<IFixedTickable> fixedTickables;
    private List<ILateTickable> lateTickables;
    #endregion

    #region SINGLETON
    public static TickManager Instance { get; private set; }
    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        tickables = new List<ITickable>();
        fixedTickables = new List<IFixedTickable>();
        lateTickables = new List<ILateTickable>();
    }
    #endregion

    #region TICK
    private void Update()
    {
        foreach (ITickable tickable in tickables)
            tickable.Tick(Time.deltaTime);
    }

    private void FixedUpdate()
    {
        foreach (IFixedTickable fixedTickable in fixedTickables)
            fixedTickable.FixedTick(Time.fixedDeltaTime);
    }

    private void LateUpdate()
    {
        foreach (ILateTickable lateTickable in lateTickables)
            lateTickable.LateTick(Time.deltaTime);
    }
    #endregion

    #region REGISTER
    public void RegisterTickable(ITickable tickable)
    {
        tickables.Add(tickable);
    }

    public void RegisterFixedTickable(IFixedTickable fixedTickable)
    {
        fixedTickables.Add(fixedTickable);
    }

    public void RegisterLateTickable(ILateTickable lateTickable)
    {
        lateTickables.Add(lateTickable);
    }
    #endregion

    #region UNREGISTER
    public void UnregisterTickable(ITickable tickable)
    {
        tickables.Remove(tickable);
    }

    public void UnregisterFixedTickable(IFixedTickable fixedTickable)
    {
        fixedTickables.Remove(fixedTickable);
    }

    public void UnregisterLateTickable(ILateTickable lateTickable)
    {
        lateTickables.Remove(lateTickable);
    }
    #endregion
}
