using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DeckManager
{
    public List<CardData> deckCards = new List<CardData>();

    private readonly CardData[] hand = new CardData[4];
    private readonly Queue<CardData> drawQueue = new Queue<CardData>();

    public event Action OnHandChanged;

    public CardData[] Hand => hand;
    public CardData NextCard => drawQueue.Count > 0 ? drawQueue.Peek() : null;

    public void Initialize(bool shuffle = true)
    {
        drawQueue.Clear();
        for (int i = 0; i < hand.Length; i++) hand[i] = null;

        List<CardData> pool = new List<CardData>();
        foreach (var c in deckCards)
        {
            if (c != null) pool.Add(c);
        }

        if (pool.Count == 0) return;

        if (shuffle)
        {
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                CardData tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }
        }

        for (int i = 0; i < pool.Count; i++)
        {
            if (i < hand.Length)
                hand[i] = pool[i];
            else
                drawQueue.Enqueue(pool[i]);
        }

        OnHandChanged?.Invoke();
    }

    public CardData GetCardAt(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= hand.Length) return null;
        return hand[slotIndex];
    }

    public void CycleSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= hand.Length) return;
        CardData played = hand[slotIndex];
        if (played == null) return;

        drawQueue.Enqueue(played);
        hand[slotIndex] = drawQueue.Count > 0 ? drawQueue.Dequeue() : played;
        OnHandChanged?.Invoke();
    }
}
