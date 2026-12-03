using System;

namespace AgentHud
{
    /// <summary>
    /// 会话数据的唯一入口：负责节流、版本号与变更通知。
    /// 视图层只认识 Current + Version，不再自己开定时器去读文件。
    /// </summary>
    public sealed class SessionStore
    {
        readonly object _gate = new object();
        Snapshot _current = new Snapshot();
        DateTime _lastRead = DateTime.MinValue;

        /// <summary>最近一次成功读取的快照（永不返回 null）。</summary>
        public Snapshot Current
        {
            get { lock (_gate) { return _current; } }
        }

        /// <summary>快照版本号，只在内容真正变化时递增。</summary>
        public int Version { get; private set; }

        /// <summary>快照发生变化时触发（在调用线程上）。</summary>
        public event Action<Snapshot> Changed;

        /// <summary>按最小间隔节流刷新。返回是否真的重新读过。</summary>
        public bool Refresh(double minIntervalSeconds)
        {
            lock (_gate)
            {
                var now = DateTime.UtcNow;
                if (minIntervalSeconds > 0 && (now - _lastRead).TotalSeconds < minIntervalSeconds)
                    return false;
                _lastRead = now;
            }

            Snapshot fresh;
            try { fresh = SessionReader.Read(); }
            catch (Exception) { return false; }

            bool changed;
            lock (_gate)
            {
                changed = fresh.Ok != _current.Ok
                          || fresh.Status != _current.Status
                          || fresh.Turn != _current.Turn
                          || fresh.Step != _current.Step
                          || fresh.LastStep != _current.LastStep
                          || fresh.LastResponse != _current.LastResponse
                          || fresh.LastPrompt != _current.LastPrompt
                          || fresh.LastTool != _current.LastTool
                          || (fresh.Events.Count > 0 && _current.Events.Count > 0
                              && fresh.Events[fresh.Events.Count - 1].Seq != _current.Events[_current.Events.Count - 1].Seq)
                          || (fresh.Events.Count > 0 && _current.Events.Count == 0);
                _current = fresh;
                if (changed) Version++;
            }

            if (changed)
            {
                var handler = Changed;
                if (handler != null) handler(fresh);
            }
            return true;
        }

        /// <summary>强制读一次（忽略节流），用于发送前后的关键判定。</summary>
        public Snapshot ReadNow()
        {
            Refresh(0);
            return Current;
        }
    }
}
