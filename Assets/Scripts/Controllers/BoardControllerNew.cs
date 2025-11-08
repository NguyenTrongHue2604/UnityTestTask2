using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BoardControllerNew : MonoBehaviour
{
    [Header("Board Settings")]
    public Transform boardParent;     
    public Transform bottomParent;
    private bool isAutoPlaying = false;
    private bool autoLoseMode = false;

    [SerializeField] private GameObject panelWin;
    [SerializeField] private GameObject panelLose;
    public GameObject tilePrefab;     
    public Sprite[] itemSprites;      
    public int rows = 6, cols = 6;
    public int maxBottom = 5;

    private List<TileItem> bottomTiles = new List<TileItem>();
    private bool isGameOver = false;

    private void Start()
    {
        Debug.Log("GenerateBoard() called from Start()");
        GenerateBoard();
    }


    void Awake()
    {
        Debug.Log("BoardControllerNew Awake() from: " + gameObject.name);
    }
    public void GenerateBoard()
    {
        if (tilePrefab == null || boardParent == null || itemSprites == null || itemSprites.Length == 0)
            return;

        Debug.Log("GenerateBoard called!");

       
        for (int i = boardParent.childCount - 1; i >= 0; i--)
            DestroyImmediate(boardParent.GetChild(i).gameObject);

        GridLayoutGroup grid = boardParent.GetComponent<GridLayoutGroup>();
        if (grid == null)
            grid = boardParent.gameObject.AddComponent<GridLayoutGroup>();

        RectTransform boardRect = boardParent.GetComponent<RectTransform>();
        float boardW = boardRect.rect.width;
        float boardH = boardRect.rect.height;

        float fillRatio = 0.3f;
        float availW = boardW * fillRatio;
        float availH = boardH * fillRatio;
        float cellSize = Mathf.Floor(Mathf.Min(availW / cols, availH / rows));

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;
        grid.cellSize = new Vector2(cellSize, cellSize);
        grid.spacing = Vector2.zero;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.padding = new RectOffset(0, 0, 0, 0);
        LayoutRebuilder.ForceRebuildLayoutImmediate(boardRect);

        
        int totalTiles = rows * cols;
        int totalTypes = itemSprites.Length;

       
        List<int> pool = new List<int>();
        int countPerType = Mathf.FloorToInt(totalTiles / (float)totalTypes);
        countPerType = Mathf.FloorToInt(countPerType / 3f) * 3;

       
        for (int i = 0; i < totalTypes; i++)
        {
            for (int j = 0; j < countPerType; j++)
                pool.Add(i);
        }

        
        while (pool.Count > totalTiles || pool.Count % 3 != 0)
            pool.RemoveAt(pool.Count - 1);

       
        while (pool.Count + 3 <= totalTiles)
        {
            int r = Random.Range(0, totalTypes);
            pool.Add(r);
            pool.Add(r);
            pool.Add(r);
        }

        
        while (pool.Count < totalTiles)
            pool.Add(pool[pool.Count % 3]);

        
        for (int i = 0; i < pool.Count; i++)
        {
            int rand = Random.Range(0, pool.Count);
            (pool[i], pool[rand]) = (pool[rand], pool[i]);
        }

        
        for (int i = 0; i < totalTiles; i++)
        {
            GameObject go = Instantiate(tilePrefab, boardParent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.sizeDelta = grid.cellSize;

            int index = pool[i];
            Image img = go.GetComponent<Image>();
            if (img != null) img.sprite = itemSprites[index];

            TileItem tile = go.GetComponent<TileItem>();
            tile.itemType = itemSprites[index].name;

            Button btn = go.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                TileItem captured = tile;
                btn.onClick.AddListener(() => OnTileSelected(captured));
            }
        }

    }







    public void OnTileSelected(TileItem tile)
    {
        if (isGameOver || tile == null) return;

        if (bottomTiles.Count >= maxBottom)
        {
            LoseGame();
            return;
        }

        
        GameObject clone = Instantiate(tilePrefab, bottomParent);
        clone.transform.localScale = Vector3.one;
        Image img = clone.GetComponent<Image>();
        TileItem cloneTile = clone.GetComponent<TileItem>();

     
        cloneTile.itemType = tile.itemType;
        if (img != null)
            img.sprite = tile.GetComponent<Image>().sprite;

        
        RectTransform cloneRect = clone.GetComponent<RectTransform>();
        RectTransform tileRect = tile.GetComponent<RectTransform>();
        cloneRect.sizeDelta = tileRect.sizeDelta;
        cloneRect.localScale = Vector3.one;

        Button btn = clone.GetComponent<Button>();
        if (btn != null)
            btn.interactable = false;

       
        bottomTiles.Add(cloneTile);

       
        Destroy(tile.gameObject);

        
        CheckForMatches();
        Debug.Log("OnTileSelected called for: " + tile.name);
    }


    void CheckForMatches()
    {
        var dict = new Dictionary<string, List<TileItem>>();
        foreach (var t in bottomTiles)
        {
            if (!dict.ContainsKey(t.itemType))
                dict[t.itemType] = new List<TileItem>();
            dict[t.itemType].Add(t);
        }

        List<TileItem> matched = new List<TileItem>();

        foreach (var kv in dict)
        {
            if (kv.Value.Count >= 3)
            {
                foreach (var t in kv.Value)
                    Destroy(t.gameObject);
                matched.AddRange(kv.Value);
            }
        }

        bottomTiles.RemoveAll(t => matched.Contains(t));

        // ✅ Thay phần này:
        StartCoroutine(CheckForWinDelayed());
    }

    private IEnumerator CheckForWinDelayed()
    {
        // Chờ Unity xoá tile thực sự
        yield return null;

        if (isGameOver) yield break;

        bool noTilesOnBoard = (boardParent == null || boardParent.childCount == 0);
        bool noTilesAtBottom = (bottomParent == null || bottomParent.childCount == 0);

        if (noTilesOnBoard && noTilesAtBottom)
        {
            WinGame();
        }
        else if (bottomTiles.Count >= maxBottom)
        {
            LoseGame();
        }
    }


    public void ResetAndGenerateNewBoard()
    {
        Debug.Log(" Reset and Generate New Board!");

       
        if (boardParent != null)
            boardParent.gameObject.SetActive(true);

        if (bottomParent != null)
            bottomParent.gameObject.SetActive(true);

        
        for (int i = boardParent.childCount - 1; i >= 0; i--)
            DestroyImmediate(boardParent.GetChild(i).gameObject);

       
        for (int i = bottomParent.childCount - 1; i >= 0; i--)
            DestroyImmediate(bottomParent.GetChild(i).gameObject);

       
        bottomTiles.Clear();
        isGameOver = false;

       
        if (panelWin != null) panelWin.SetActive(false);
        if (panelLose != null) panelLose.SetActive(false);

        
        StartCoroutine(GenerateNewBoardNextFrame());
    }
    private IEnumerator GenerateNewBoardNextFrame()
    {
        yield return null; // chờ 1 frame
        GenerateBoard();
        Debug.Log("✅ New board generated!");
    }



    private void CheckForWin()
{
    if (isGameOver) return;

    bool noTilesOnBoard = boardParent.childCount == 0;
    bool noTilesAtBottom = bottomParent.childCount == 0;

    if (noTilesOnBoard && noTilesAtBottom)
    {
        WinGame();
    }
}


    private void WinGame()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("YOU WIN!");
        if (panelWin != null)
            panelWin.SetActive(true);

       
       
    }

    private void LoseGame()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("YOU LOSE!");
        if (panelLose != null)
            panelLose.SetActive(true);


        if (boardParent != null)
            boardParent.gameObject.SetActive(false);
    }
    // ================= AUTO PLAY SECTION ===================

    public void StartAutoPlay(bool loseMode = false)
    {
        if (isAutoPlaying || isGameOver) return;

        isAutoPlaying = true;
        autoLoseMode = loseMode;

        Debug.Log(loseMode ? " Auto Lose Mode Started" : " Auto Win Mode Started");
        StartCoroutine(AutoPlayRoutine());
    }

    private IEnumerator AutoPlayRoutine()
    {
        while (!isGameOver && isAutoPlaying)
        {
            if (boardParent == null || boardParent.childCount == 0)
                break;

            List<TileItem> allTiles = new List<TileItem>();
            foreach (Transform t in boardParent)
            {
                TileItem tile = t.GetComponent<TileItem>();
                if (tile != null)
                    allTiles.Add(tile);
            }

            if (allTiles.Count == 0)
            {
                WinGame();
                break;
            }

            
            TileItem chosenTile = null;

            if (autoLoseMode)
            {
               
                chosenTile = allTiles[Random.Range(0, allTiles.Count)];
            }
            else
            {
                
                chosenTile = FindBestTileForMatch(allTiles);
                if (chosenTile == null)
                    chosenTile = allTiles[Random.Range(0, allTiles.Count)];
            }

            if (chosenTile != null)
                OnTileSelected(chosenTile);

            yield return new WaitForSeconds(0.5f);
        }

        isAutoPlaying = false;
        Debug.Log(" Auto Play Stopped");
    }

    
    private TileItem FindBestTileForMatch(List<TileItem> tiles)
    {
        var bottomCount = new Dictionary<string, int>();

        foreach (var t in bottomTiles)
        {
            if (!bottomCount.ContainsKey(t.itemType))
                bottomCount[t.itemType] = 0;
            bottomCount[t.itemType]++;
        }

       
        foreach (var tile in tiles)
        {
            if (bottomCount.ContainsKey(tile.itemType) && bottomCount[tile.itemType] == 2)
                return tile;
        }

      
        foreach (var tile in tiles)
        {
            if (bottomCount.ContainsKey(tile.itemType) && bottomCount[tile.itemType] == 1)
                return tile;
        }

        
        return null;
    }


}
