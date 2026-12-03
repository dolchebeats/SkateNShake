using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour {

    public static ShopManager Instance;
    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
#if UNITY_EDITOR
        RememberMaterialState();
#endif
    }

#if UNITY_EDITOR
    // RefreshUI writes colours/textures straight into the Deck/Trucks/Wheels/Graphic material
    // assets. In the Editor that permanently changes the .mat files (Deck.mat shows up as modified
    // in git after every play). Remember the originals and put them back when play mode ends.
    private readonly Dictionary<Material, (Color baseColor, Color color, Texture baseMap)> savedMaterials = new();

    private void RememberMaterialState() {
        foreach (var mat in new[] { deck, trucks, wheels, graphic }) {
            if (mat == null || savedMaterials.ContainsKey(mat)) continue;
            savedMaterials[mat] = (
                mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white,
                mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white,
                mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null);
        }
    }

    private void OnDestroy() {
        foreach (var kv in savedMaterials) {
            if (kv.Key == null) continue;
            if (kv.Key.HasProperty("_BaseColor")) kv.Key.SetColor("_BaseColor", kv.Value.baseColor);
            if (kv.Key.HasProperty("_Color")) kv.Key.SetColor("_Color", kv.Value.color);
            if (kv.Key.HasProperty("_BaseMap")) kv.Key.SetTexture("_BaseMap", kv.Value.baseMap);
        }
    }
#endif

    // A save made with a different shop list can hold indexes that no longer exist,
    // which made RefreshUI throw IndexOutOfRangeException on start.
    private void ValidateSave() {
        SaveData save = SaveManager.saveData;
        SaveData defaults = new SaveData();
        int n = shopItemsSO.Length;
        save.ownedItems.RemoveAll(i => i < 0 || i >= n);
        foreach (int i in defaults.ownedItems) if (!save.ownedItems.Contains(i)) save.ownedItems.Add(i);
        if (save.deck < 0 || save.deck >= n) save.deck = defaults.deck;
        if (save.trucks < 0 || save.trucks >= n) save.trucks = defaults.trucks;
        if (save.wheels < 0 || save.wheels >= n) save.wheels = defaults.wheels;
        if (save.graphic < 0 || save.graphic >= n) save.graphic = defaults.graphic;
    }

    public TMP_Text walletText;
    public ShopItemSO[] shopItemsSO;

    List<GameObject> shopObjects = new List<GameObject>();

    public Material deck, trucks, wheels, graphic;

    public GameObject shopTemplate;
    public GameObject deckStock;
    public GameObject truckStock;
    public GameObject wheelStock;
    public GameObject graphicStock;


    public void RefreshUI() {
        //StartCoroutine(takeShopImage());
        ValidateSave();

        deckStock.transform.parent.parent.gameObject.SetActive(true);
        truckStock.transform.parent.parent.gameObject.SetActive(true);
        wheelStock.transform.parent.parent.gameObject.SetActive(true);
        graphicStock.transform.parent.parent.gameObject.SetActive(true);

        deck.color = shopItemsSO[SaveManager.saveData.deck].rgb;
        trucks.color = shopItemsSO[SaveManager.saveData.trucks].rgb;
        wheels.color = shopItemsSO[SaveManager.saveData.wheels].rgb;
        if (shopItemsSO[SaveManager.saveData.graphic].texture != null) {
            graphic.SetTexture("_BaseMap", shopItemsSO[SaveManager.saveData.graphic].texture);
            graphic.color = Color.white;
        } else {
            graphic.color = new Color(0, 0, 0, 0);
        }
        walletText.text = "SKATESHOP\nCOINS: " + SaveManager.saveData.coins;
        List<GameObject> clonedObjs = new List<GameObject>(shopObjects);
        foreach (GameObject obj in clonedObjs) {
            shopObjects.Remove(obj);
            Destroy(obj);
        }

        for (int i = 0; i < shopItemsSO.Length; i++) {

            GameObject newObj = Instantiate(shopTemplate);
            ShopTemplate template = newObj.GetComponent<ShopTemplate>();
            template.shopItem = shopItemsSO[i];
            if (shopItemsSO[i].type == "deck") {
                
                template.transform.SetParent( deckStock.transform , true );
            }
            else if (shopItemsSO[i].type == "trucks") {
                
                template.transform.SetParent( truckStock.transform , true );                
            }               
            else if (shopItemsSO[i].type == "wheels") { 
                
                 template.transform.SetParent( wheelStock.transform , true );
            } else if (shopItemsSO[i].type == "graphic") {
                template.transform.SetParent(graphicStock.transform, true);
            }
            
            template.Refresh();

            shopObjects.Add(newObj);
            newObj.transform.localScale = Vector3.one;
            
        }
        deckStock.transform.parent.parent.gameObject.SetActive(false);
        truckStock.transform.parent.parent.gameObject.SetActive(false);
        wheelStock.transform.parent.parent.gameObject.SetActive(false);
        graphicStock.transform.parent.parent.gameObject.SetActive(false);

    }

    public void PurchaseItem(ShopItemSO shopItem) {

        bool hasItem = SaveManager.saveData.ownedItems.Contains(Array.IndexOf(shopItemsSO, shopItem));

        if (hasItem) {
            if (shopItem.type == "deck") {
                SaveManager.saveData.deck = Array.IndexOf(shopItemsSO ,shopItem);
            } else if (shopItem.type == "trucks") {
                SaveManager.saveData.trucks = Array.IndexOf(shopItemsSO, shopItem);
            } else if (shopItem.type == "wheels") {
                SaveManager.saveData.wheels = Array.IndexOf(shopItemsSO, shopItem);
            } else if (shopItem.type == "graphic") {
                SaveManager.saveData.graphic = Array.IndexOf(shopItemsSO, shopItem);
            }

        } else if (SaveManager.saveData.coins >= shopItem.cost) {
            SaveManager.saveData.coins -= shopItem.cost;
            SaveManager.saveData.ownedItems.Add(Array.IndexOf(shopItemsSO, shopItem));
            if (shopItem.type == "deck") {
                SaveManager.saveData.deck = Array.IndexOf(shopItemsSO, shopItem); ;
            }
            else if (shopItem.type == "trucks") {
                SaveManager.saveData.trucks = Array.IndexOf(shopItemsSO, shopItem);
            }
            else if (shopItem.type == "wheels") {
                SaveManager.saveData.wheels = Array.IndexOf(shopItemsSO, shopItem);
            } else if (shopItem.type == "graphic") {
                SaveManager.saveData.graphic = Array.IndexOf(shopItemsSO, shopItem);
            }
        }
        SaveManager.Save();
        RefreshUI();
    }

    /*public void InitializeSave(SaveData save) {
        save.ownedItems.Add(shopItemsSO[0]);
        save.deck = shopItemsSO[0];
        save.ownedItems.Add(shopItemsSO[1]);
        save.deck = shopItemsSO[1];
        save.ownedItems.Add(shopItemsSO[2]);
        save.deck = shopItemsSO[2];
    }*/

    /*public IEnumerator takeShopImage() {
        for (int i = 0; i < shopItemsGFX.Length; i++) {
            yield return new WaitForEndOfFrame();
;
            
            Color rgb = shopItemsGFX[i].rgb;
            GameObject stock = null;

            Texture2D texture = new Texture2D(1024, 1024, TextureFormat.ARGB32, false);
            Rect rect = new Rect(0, 0, 1024, 1024);
            stock = graphicStocKModel;
            GameObject objectToDestroy = Instantiate(stock);
            Camera camera = stock.GetComponentInChildren<Camera>();
            deck.color = rgb;
            graphic.SetTexture("_BaseMap", shopItemsGFX[i].texture);
            graphic.color = Color.white;
            RenderTexture renderTexture = new RenderTexture(1024, 1024, 24);
            camera.targetTexture = renderTexture;
            yield return new WaitForEndOfFrame();
            camera.Render();
            RenderTexture currentRenderTexture = RenderTexture.active;
            RenderTexture.active = renderTexture;
            texture.ReadPixels(rect, 0, 0);
            texture.Apply();
            byte[] bytes = texture.EncodeToPNG();
            File.WriteAllBytes(Application.dataPath + "/Screenshots/" + shopItemsGFX[i].name + ".png", bytes);
            camera.targetTexture = null;
            RenderTexture.active = currentRenderTexture;
            Destroy(renderTexture);
            Destroy(objectToDestroy);
            //psprite = Sprite.Create(texture, rect, Vector2.zero);
            //sscounter++;
            yield return new WaitForEndOfFrame();
        }

        //return sprite;
    }

    /*public Sprite TakeShopImage(string type, Color rgb) {
        Sprite sprite=null;
        ptype = type;
        prgb = rgb;
        
        return psprite;
    }*/
}
