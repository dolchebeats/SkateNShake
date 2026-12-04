using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlotSpawner : MonoBehaviour {
    private int initAmount = 2;
    private float plotSize = 56f;
    private float lastZPos = 27.5f;
    Transform player;
    [SerializeField] float despawnDistance = 30f;

    private List<GameObject> activePlots = new List<GameObject>();
    private PrefabPool pool;

    void Start() {
        player = GameManager.Instance.transform;
        pool = new PrefabPool(transform);


        for (int i = 0; i < initAmount; i++) {
            SpawnPlot(SpawnManager.Instance.CurrentThemeIndex);
        }
    }

    void Update() {
        DespawnBehindPlayer();
    }

    public void SpawnPlot(int themeIndex) {
        List<GameObject> theme = SpawnManager.Instance.themes[themeIndex].plots;

        float zPos = lastZPos + plotSize;
        GameObject plotLeft = pool.Get(theme[Random.Range(0, theme.Count)], new Vector3(0, 0, zPos), Quaternion.identity);
        GameObject plotRight = pool.Get(theme[Random.Range(0, theme.Count)], new Vector3(0, 0, zPos), Quaternion.Euler(0, 180, 0));

        activePlots.Add(plotLeft);
        activePlots.Add(plotRight);

        lastZPos += plotSize;
    }

    private void DespawnBehindPlayer() {
        for (int i = activePlots.Count - 1; i >= 0; i--) {
            if (activePlots[i] != null &&
                activePlots[i].transform.position.z < player.position.z - despawnDistance) {

                pool.Release(activePlots[i]);
                activePlots.RemoveAt(i);
            }
        }
    }

}
