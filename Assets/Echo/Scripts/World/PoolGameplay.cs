using UnityEngine;

namespace Echo
{
    public sealed partial class EchoWorld
    {
        private Transform poolDrain, poolPower;
        private GameObject poolWater, poolExitLight;

        private void RefreshPool(RunState state)
        {
            if (poolWater != null) poolWater.SetActive(state.poolStage == 0);
            if (poolExitLight != null) poolExitLight.SetActive(state.poolStage == 2);
        }
    }
}
