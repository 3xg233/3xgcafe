using System;
using System.Threading.Tasks;

namespace AgentHud
{
    /// <summary>
    /// 判定"这一轮答完了没有"，并把回答原文取回来。
    ///
    /// 为什么不能只看 turn 前进：
    ///   DSH 的投影缓存里，进行中的一轮 <c>turnOutline.turns[last].response</c> 是空字符串，
    ///   只有这一轮真正写完才会填入。所以"等 response 从空变非空"本身就是最可靠的完成信号；
    ///   而"等 turn 前进"在长回合里可靠但慢（要等下一个 turn 开始），只能作辅判据。
    ///
    /// 判据（任一成立即完成）：
    ///   A. turn 前进 且 response 非空且不同于发送前的旧回答；
    ///   B. response 非空、不同于旧回答，且长度连续 <see cref="StablePolls"/> 次轮询保持不变（写完就不再变）。
    /// 永不主动失败：超时返回 null，由调用方显示"等待中"。
    /// </summary>
    public static class AnswerWatcher
    {
        public const int PollMs = 250;
        public const int StablePolls = 6;     // 1.5 秒长度不变
        public const int MaxPolls = 2400;     // 10 分钟

        public static async Task<string> WaitAsync(SessionStore store, int baseTurn, string baseResponse)
        {
            string previous = baseResponse ?? "";
            int lastLen = -1;
            int stable = 0;

            for (int i = 0; i < MaxPolls; i++)
            {
                await Task.Delay(PollMs);

                var s = store.ReadNow();
                string resp = (s.LastResponse ?? "").Trim();

                bool moved = resp.Length > 0 && resp != previous;
                if (moved)
                {
                    if (s.Turn > baseTurn) return resp;               // 判据 A

                    if (resp.Length == lastLen) stable++;
                    else { stable = 0; lastLen = resp.Length; }

                    if (stable >= StablePolls) return resp;           // 判据 B
                }
                else
                {
                    stable = 0;
                    lastLen = -1;
                }

                if (i > 0 && i % 20 == 0)
                {
                    SendJournal.Step(string.Format(
                        "poll t={0} base={1} len={2} stable={3} st={4}",
                        s.Turn, baseTurn, resp.Length, stable, s.Status));
                }
            }

            SendJournal.Step("answer timeout");
            return null;
        }
    }
}
