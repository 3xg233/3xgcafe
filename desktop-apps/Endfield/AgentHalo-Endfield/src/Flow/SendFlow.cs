using System;
using System.Threading.Tasks;

namespace AgentHud
{
    /// <summary>一次发送经历的全部阶段。UI 只认这个枚举。</summary>
    public enum SendPhase
    {
        Idle,        // 待命
        Charging,    // 蓄力（有动画，无副作用）
        Injecting,   // 正在把文字塞进 DSH
        Verifying,   // 已按下回车，确认消息确实进去了
        Awaiting,    // 等 DSH 答完
        Completed,   // 摘要已回传
        Aborted      // 中止（闸门、超时、注入失败）
    }

    /// <summary>
    /// 发送状态的唯一持有者。
    ///
    /// 设计约定：
    ///   · 只有它写 Phase；UI 只读 Phase 并据此换色/换文案，绝不反向推断。
    ///   · 所有副作用（激活窗口、剪贴板、键盘、鼠标）都在这里发生。
    ///   · 所有动画只通过事件请求，视图自己决定怎么演。
    ///   · 任何一步失败都走 Abort()，保证 Phase 一定回到可发送的终态。
    /// </summary>
    public sealed class SendFlow
    {
        // DSH 输入框在窗口内的相对位置（换来换去就改这两个数字）
        public const double InputFx = 0.44;
        public const double InputFy = 0.928;

        const int ChargeSteps = 20;
        const int ChargeStepMs = 60;
        const int VerifyPolls = 20;
        const int VerifyPollMs = 400;

        readonly SessionStore _store;
        IntPtr _hud;

        public SendFlow(SessionStore store, IntPtr hudHandle)
        {
            _store = store;
            _hud = hudHandle;
            Phase = SendPhase.Idle;
            Note = "";
            LastSummary = "";
        }

        public SendPhase Phase { get; private set; }

        /// <summary>给人看的一行状态说明（READY / LOCKED · 原因 / SENT …）。</summary>
        public string Note { get; private set; }

        public string LastSummary { get; private set; }
        public DateTime SummaryAt { get; private set; }
        public string LastError { get; private set; }

        /// <summary>阶段变化（UI 据此换色、换状态词）。</summary>
        public event Action<SendPhase> PhaseChanged;

        /// <summary>蓄力进度 0..100。</summary>
        public event Action<int> ChargeChanged;

        /// <summary>屏幕白闪强度 0..1。</summary>
        public event Action<double> Flash;

        /// <summary>注入完成的爆发。</summary>
        public event Action Burst;

        /// <summary>摘要生成完毕。</summary>
        public event Action<string> SummaryReady;

        public bool Busy
        {
            get
            {
                return Phase == SendPhase.Charging || Phase == SendPhase.Injecting
                       || Phase == SendPhase.Verifying || Phase == SendPhase.Awaiting;
            }
        }

        public void SetHudHandle(IntPtr h) { _hud = h; }

        /// <summary>回到待命（摘要仍然保留）。</summary>
        public void Reset()
        {
            if (Busy) return;
            Enter(SendPhase.Idle);
            Note = "";
        }

        public async Task<bool> SubmitAsync(string raw)
        {
            string text = (raw ?? "").Trim();
            if (text.Length == 0)
            {
                Note = "\u5148\u8f93\u5165\u6307\u4ee4";
                return false;
            }
            if (Busy) return false;

            var before = _store.ReadNow();
            int baseTurn = before.Turn;
            string baseResponse = before.LastResponse ?? "";

            var gate = Sender.Check(_hud);
            if (!Sender.AllowSend(gate))
            {
                Note = gate.Reason;
                SendJournal.Step("blocked: " + gate.Reason);
                Enter(SendPhase.Aborted);
                LastError = gate.Reason;
                return false;
            }

            // ---- 1. 蓄力（纯视觉，不碰 DSH）---------------------------------
            Enter(SendPhase.Charging);
            for (int i = 1; i <= ChargeSteps; i++)
            {
                RaiseCharge(i * 100 / ChargeSteps);
                await Task.Delay(ChargeStepMs);
            }
            await Task.Delay(120);

            // ---- 2. 注入前再查一次闸门 -------------------------------------
            gate = Sender.Check(_hud);
            if (!Sender.AllowSend(gate))
            {
                Abort("ABORTED \u00B7 " + gate.Reason);
                return false;
            }

            // ---- 3. 注入 ---------------------------------------------------
            Enter(SendPhase.Injecting);
            SendJournal.Step(string.Format("inject: len={0} hwnd=0x{1:X} covered={2} min={3} same={4}",
                text.Length, gate.Hwnd.ToInt64(), gate.Covered, gate.Minimized, gate.SameScreen));

            bool wasMinimized = gate.Minimized;
            if (!Sender.Activate(gate.Hwnd))
            {
                Abort("ABORTED \u00B7 \u65e0\u6cd5\u6fc0\u6d3b DSH");
                return false;
            }
            await Task.Delay(160);

            string clipboard = Sender.SaveClipboard();
            try
            {
                Sender.ClickRelative(gate.Hwnd, InputFx, InputFy);
                await Task.Delay(90);
                Sender.SetClipboard(text);
                Sender.Paste();
                await Task.Delay(120);
                Sender.PressEnter();
                await Task.Delay(120);
            }
            catch (Exception ex)
            {
                SendJournal.Step("inject error: " + ex.Message);
            }
            finally
            {
                Sender.SetClipboard(clipboard);
            }

            if (wasMinimized) Sender.Minimize(gate.Hwnd);
            await Task.Delay(140);

            RaiseBurst();
            await CeremonyAsync();

            // ---- 4. 确认消息真的进去了 -------------------------------------
            Enter(SendPhase.Verifying);
            string probe = text.Length >= 10 ? text.Substring(0, 10) : text;
            bool seen = false;
            for (int i = 0; i < VerifyPolls && !seen; i++)
            {
                if (i > 0) await Task.Delay(VerifyPollMs);
                var now = _store.ReadNow();
                seen = now.Turn > baseTurn
                       || (now.LastPrompt ?? "").IndexOf(probe, StringComparison.Ordinal) >= 0;
            }
            SendJournal.Step("verify seen=" + seen);

            // ---- 5. 等回答 --------------------------------------------------
            PendingSend.Save(baseTurn);   // 进程若在等待期间重启，下次启动可接着等
            Enter(SendPhase.Awaiting);
            string answer = await AnswerWatcher.WaitAsync(_store, baseTurn, baseResponse);
            if (string.IsNullOrEmpty(answer))
            {
                Abort("TIMEOUT \u00B7 \u7b49\u5f85\u56de\u7b54\u8d85\u65f6");
                return false;
            }

            // ---- 6. 摘要 ----------------------------------------------------
            PendingSend.Clear();
            LastSummary = Summarizer.Make(answer);
            SummaryAt = DateTime.UtcNow;
            SendJournal.Step("answer len=" + answer.Length);
            Enter(SendPhase.Completed);
            Note = "DONE";
            RaiseFlash(0.40);

            var handler = SummaryReady;
            if (handler != null) handler(LastSummary);
            return true;
        }

        /// <summary>启动时接着等上一次没等到回答的发送（进程重启场景）。</summary>
        public async Task ResumeAsync()
        {
            int baseTurn;
            if (!PendingSend.TryLoad(out baseTurn)) return;

            var snap = _store.ReadNow();
            if (snap.Turn <= baseTurn && !IsBusySnapshot(snap))
            {
                PendingSend.Clear();   // 那一轮已经结束且没有新回答，无从补回
                return;
            }

            SendJournal.Step("resume base=" + baseTurn);
            Enter(SendPhase.Awaiting);
            string answer = await AnswerWatcher.WaitAsync(_store, baseTurn, "");
            if (string.IsNullOrEmpty(answer)) return;   // 仍在等，交给下一次轮询

            PendingSend.Clear();
            LastSummary = Summarizer.Make(answer);
            SummaryAt = DateTime.UtcNow;
            SendJournal.Step("answer(resumed) len=" + answer.Length);
            Enter(SendPhase.Completed);
            var h = SummaryReady;
            if (h != null) h(LastSummary);
        }

        static bool IsBusySnapshot(Snapshot s)
        {
            return s.Status == "THINKING" || s.Status == "TOOL";
        }

        async Task CeremonyAsync()
        {
            RaiseFlash(0.62);
            await Task.Delay(150);
            RaiseFlash(0.42);
            await Task.Delay(150);
            RaiseFlash(0.26);
        }

        void Abort(string why)
        {
            PendingSend.Clear();
            LastError = why;
            Note = why;
            SendJournal.Step("FAIL " + why);
            Enter(SendPhase.Aborted);
            RaiseFlash(0.35);
        }

        void Enter(SendPhase phase)
        {
            Phase = phase;
            var handler = PhaseChanged;
            if (handler != null) handler(phase);
        }

        void RaiseCharge(int percent)
        {
            var handler = ChargeChanged;
            if (handler != null) handler(percent);
        }

        void RaiseFlash(double strength)
        {
            var handler = Flash;
            if (handler != null) handler(strength);
        }

        void RaiseBurst()
        {
            var handler = Burst;
            if (handler != null) handler();
        }
    }
}