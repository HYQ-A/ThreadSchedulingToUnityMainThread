using UnityEngine;
using System.Collections.Concurrent;
using System;

/// <summary>
/// 一个简单的调度程序，用于将操作从任何线程排队到Unity的主线程上执行。
/// 后续可继续优化
/// </summary>
public class UnityMainThreadDispatcher : MonoBehaviour
{
    private static readonly ConcurrentQueue<Action> _executionQueue = new ConcurrentQueue<Action>();
    private static UnityMainThreadDispatcher _instance = null;

    #region 单例实现
    /// <summary>
    /// 单例实例。
    /// </summary>
    public static UnityMainThreadDispatcher Instance
    {
        get
        {
            if (_instance == null)
            {
                // 这个查找和创建逻辑在从非主线程调用时是不安全的。
                // 我们依赖下面的Initialize方法来确保在需要时实例已经存在。
                Debug.LogError("UnityMainThreadDispatcher尚未初始化。请确保它在场景中或被自动初始化。");
                // 为防止空引用，我们还是尝试创建一个，但这表明了初始化流程有问题。
                var go = new GameObject("UnityMainThreadDispatcher_Fallback");
                _instance = go.AddComponent<UnityMainThreadDispatcher>();
            }
            return _instance;
        }
    }

    #endregion
    
    /// <summary>
    /// 使用此方法确保在游戏启动时，在主线程上创建实例。
    /// 这可以防止在后台线程中首次访问Instance时出现线程安全问题。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Initialize()
    {
        if (_instance == null)
        {
            // 在主线程上安全地查找或创建实例
            _instance = FindObjectOfType<UnityMainThreadDispatcher>();
            if (_instance == null)
            {
                var go = new GameObject("UnityMainThreadDispatcher");
                _instance = go.AddComponent<UnityMainThreadDispatcher>();
            }
        }
    }

    void Awake()
    {
        // 确保在场景加载时不会销毁此对象
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }

    void Update()
    {
        // 在每帧的Update中，检查队列并执行所有待处理的操作
        while (_executionQueue.TryDequeue(out var action))
        {
            action.Invoke();
        }
    }

    /// <summary>
    /// 将一个Action排队，以便在主线程上执行。
    /// </summary>
    /// <param name="action">要执行的Action。</param>
    public void Enqueue(Action action)
    {
        _executionQueue.Enqueue(action);
    }
}