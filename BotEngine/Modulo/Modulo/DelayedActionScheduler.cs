using System;
using System.Collections.Concurrent;
using System.Threading;

namespace Full_Bot
{
    internal static class DelayedActionScheduler
    {
        private sealed class ScheduledItem
        {
            public string Key;
            public DateTime DueUtc;
            public Action Callback;
            public int Cancelled;
        }

        private static readonly ConcurrentQueue<ScheduledItem> _queue = new ConcurrentQueue<ScheduledItem>();
        private static readonly ConcurrentDictionary<string, ScheduledItem> _byKey = new ConcurrentDictionary<string, ScheduledItem>(StringComparer.OrdinalIgnoreCase);
        private static readonly object _sync = new object();
        private static Timer _timer;

        private static void EnsureTimerStarted()
        {
            if (_timer != null)
                return;

            lock (_sync)
            {
                if (_timer == null)
                {
                    _timer = new Timer(Tick, null, dueTime: 50, period: 50);
                }
            }
        }

        internal static void Schedule(int delayMs, Action action, string key = null, bool replaceExisting = true)
        {
            if (action == null)
                return;

            EnsureTimerStarted();

            DateTime due = DateTime.UtcNow.AddMilliseconds(Math.Max(0, delayMs));
            var item = new ScheduledItem
            {
                Key = key,
                DueUtc = due,
                Callback = action,
                Cancelled = 0
            };

            if (!string.IsNullOrWhiteSpace(key))
            {
                if (_byKey.TryGetValue(key, out var existing))
                {
                    if (!replaceExisting && existing.Cancelled == 0 && existing.DueUtc > DateTime.UtcNow)
                        return;

                    Interlocked.Exchange(ref existing.Cancelled, 1);
                }

                _byKey[key] = item;
            }

            _queue.Enqueue(item);
        }

        internal static void Cancel(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return;

            if (_byKey.TryRemove(key, out var item))
                Interlocked.Exchange(ref item.Cancelled, 1);
        }

        private static void Tick(object state)
        {
            DateTime now = DateTime.UtcNow;
            int count = _queue.Count;

            for (int i = 0; i < count; i++)
            {
                if (!_queue.TryDequeue(out var item))
                    break;

                if (Volatile.Read(ref item.Cancelled) != 0)
                    continue;

                if (item.DueUtc > now)
                {
                    _queue.Enqueue(item);
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(item.Key))
                    _byKey.TryRemove(item.Key, out _);

                try
                {
                    item.Callback?.Invoke();
                }
                catch (Exception ex)
                {
                    CultivoNavigationBase.Log($"[SetTimeout:{item.Key ?? "anon"}] Erro: {ex.Message}");
                }
            }
        }
    }
}