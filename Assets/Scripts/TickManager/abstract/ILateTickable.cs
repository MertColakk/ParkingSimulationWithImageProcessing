using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ILateTickable
{
    void LateTick(float lateDeltaTime);
}
