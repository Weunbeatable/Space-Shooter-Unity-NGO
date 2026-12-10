using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public abstract class FilterStrategy : NetworkBehaviour
{
    public abstract IEnumerable<GameObject> Filter(IEnumerable<GameObject> objectsToFilter);

}
