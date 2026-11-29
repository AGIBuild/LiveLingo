<div align="center">

# LiveLingo

**怎么顺嘴怎么说，写回输入框的永远是干净成稿。**

在任意应用里按下快捷键唤起轻量浮窗，用中英混杂的自然口语边想边说——**倒叙目标归位、中途改口剪枝、事实锚点校验、中英实时互译**一步到位，按下 `Enter` 直接写回原光标处。

[English](./README.md) · **简体中文** · [下载最新版](https://github.com/AGIBuild/LiveLingo/releases/latest) · [更新日志](./CHANGELOG.md) · [开发指南](./CONTRIBUTING.md)

[![Release](https://img.shields.io/github/v/release/AGIBuild/LiveLingo?label=%E6%9C%80%E6%96%B0%E7%89%88%E6%9C%AC&color=4358d8)](https://github.com/AGIBuild/LiveLingo/releases/latest)
[![Platform](https://img.shields.io/badge/%E5%B9%B3%E5%8F%B0-macOS%20Apple%20Silicon%20%7C%20Windows%20x64-136f47)](#%E5%AE%89%E8%A3%85%E4%B8%8E%E4%B8%8A%E6%89%8B)
[![Privacy](https://img.shields.io/badge/%E9%9A%90%E7%A7%81-%E9%BB%98%E8%AE%A4%20100%25%20%E6%9C%AC%E6%9C%BA%E7%A6%BB%E7%BA%BF-2648b0)](#%E9%9A%90%E7%A7%81%E4%B8%8E%E5%AE%89%E5%85%A8%E8%AE%BE%E8%AE%A1)

</div>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/composer-hero-zh-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/assets/composer-hero-zh-light.png">
  <img alt="LiveLingo 浮窗在 Cursor 输入框上方进行宽屏分屏对照与 AI 任务指令润色" src="docs/assets/composer-hero-zh-light.png">
</picture>

> **上图实拍：** 在 **Cursor** 中按 `Ctrl+Alt+T` 唤起浮窗。左侧是边想边说的真实口述——包含中途自我推翻（*“先把客户端重试设成 3 次吧……哦不对，网关层已经有重试了，干脆把自动重试关掉”*）与易混单位强调（*“30 秒不是 30 分钟”*）；右侧自动提炼出结构清晰、代码符号带反引号的 **AI 任务指令**，经 **事实锚点门禁** 校验通过后，按 `Enter` 直接写回下方输入框。

---

## 为什么值得一试？

大多数语音工具要么只给出一堆带“呃、那个”和断句错误的识别草稿，要么把你的话直接丢给不受控的大模型——漏掉否定词、残留改口前的旧数字，甚至把一句 20 字的短纠偏硬套进四五个空洞标题和“你是一位资深架构师”的八股套话里。

**LiveLingo 2.6** 围绕一个极简浮窗（**Composer**）彻底打磨了“真人口述 → 高质量成稿”的最后一公里：

- **专为 AI 结对编程与高效办公而生的多场景流式润色**：说话时后台自动预热本地模型 KV 缓存；停麦瞬间按场景流式输出成稿。在 **AI 任务指令（`⌘1`）** 下，自动把铺垫在最后的真实指令置顶、彻底剪除中途改口推翻的废案（如被否决的“重试 3 次”）、独立列出正负硬性护栏，且**短句纠偏免套壳直出、复杂委派按需分节**。
- **认识你当前所在的应用，零多余常驻按钮**：在 `Cursor / VS Code / Windsurf / Claude / 终端` 唤起自动落位 **AI 任务指令**；在 `Linear / Jira / 滴答清单` 落位 **待办与派单**；在 `飞书文档 / Notion / Word` 落位 **汇报与纪要**；在 `邮件客户端` 落位 **得体书面**；在 `微信 / Slack` 落位 **口语顺句**。手动切换一次即自动记为该应用的专属偏好。
- **确定性双门禁兜底，拒绝大模型幻觉与越界抢答**：每次润色都经过 `VerbatimGate`（字级保真）或 `FactAnchorGate`（事实锚点校验）把关——锁死生效数字、否定极性、术语与 `` `代码标识符` ``；一旦模型擅自写起实现代码（越界执行）或注入角色扮演废话，立即触发单次定向自修或安全拦截。原话全程保留，随时一键切换模式或单句改回原话。
- **真正听得懂中英混杂的程序员口语**：采用 `X-ASR 480 ms` 实时流式预览 + `Qwen3-ASR 1.7B` 句末高精度重识别双阶段流水线，自带 **48 个高频中英研发与 AI 热词**（`Agent`、`Skill`、`MCP`、`Prompt`、`PR`、`API`、`SDK`、`CLI` 等），支持自定义锁定译法，还能在浮窗改字时一键 **「保存并记入纠错」**（如把常听错的 `Scale ⇒ Skill`、`六零九 ⇒ LiveLingo` 永久教会它）。
- **三路引擎自由切换：本机内置 · 本机共享宿主（0 额外内存）· 按需云端**：既可一键下载 SHA256 强校验的旗舰本地模型，也能**自动发现并零拷贝复用本机已运行的 LM Studio、Ollama、Bionic、Llama.app**，或按环节独立接入 **Microsoft Foundry / OpenAI / 阿里云百炼 `Qwen-Audio-3.1-ASR`**。

---

## 最新界面一览

### 单一输出胶囊：5 大内置润色场景 + 中英实时互译

| 多场景输出与润色菜单（`⌘1`–`⌘5`、`⌘T`、`⌘0`） | 宽屏分屏对照与中英实时互译 |
|---|---|
| ![浮窗输出与多场景润色菜单](docs/assets/composer-modes-zh.png) | ![浮窗宽屏对照与实时中英翻译](docs/assets/composer-translate-zh.png) |

同一段口述在停麦后可**零损来回切换**不同场景或翻译——原始识别单元常驻内存，切换无需重说：

| 模式 | 快捷键 | 智能匹配的宿主应用 | 核心能力 | 安全校验门禁 |
|---|---|---|---|---|
| **AI 任务指令** | `⌘1` / `Ctrl+1` | Cursor、VS Code、Windsurf、Claude、ChatGPT、各类终端与 JetBrains IDE | 倒叙目标归位、剪除改口废案、分离正负硬性护栏、保留 `` `代码符号` ``；短话免标题直出，复杂任务按需分节 | `FactAnchorGate` + 防越界写代码 |
| **口语顺句** | `⌘2` / `Ctrl+2` | 微信、Slack、Teams *（全局默认起点）* | 接好被停顿切碎的半句话，去掉“呃/那个/就是”等口头语与重复结巴，修同音错字并保留真人语气 | `VerbatimGate` 字级保真 |
| **得体书面** | `⌘3` / `Ctrl+3` | Apple Mail、Outlook、Thunderbird、Superhuman | 理顺因果与指代，写成克制得体的邮件或 PR 评审段落，显式封杀“赋能/抓手/闭环”等公文套话 | `FactAnchorGate` |
| **待办与派单** | `⌘4` / `Ctrl+4` | Linear、Jira、提醒事项、Todoist、Things、滴答清单 | 剥离闲聊与当场否决的设想，提炼动词开头的 `- [ ]` 任务清单；保留原话提及的负责人/前置条件，绝不编造排期 | `FactAnchorGate` |
| **汇报与纪要** | `⌘5` / `Ctrl+5` | 飞书文档、Notion、Obsidian、Confluence、Word、Pages | 金字塔结论先行（`BLUF`），归纳关键决策、指标数值与下一步行动 | `FactAnchorGate` |
| **翻译（`→ English / 中文`）** | `⌘T` / `Ctrl+T` | 任意应用（`⌘L` 一键互换目标语种） | 中英双向增量翻译，严格保护代码块、反引号字面量、URL 与术语表译法 | 字面量与术语强锁死 |
| **原话（不整理）** | `⌘0` / `Ctrl+0` | 任意应用 | 不做任何润色改写，直接输出原始识别或输入文本 | 原样直通 |

> 需要团队专属格式？在 **设置 → 润色场景** 中点击 **「+ 添加润色方式」**，可直接使用 **Bug 缺陷与复现**、**需求规格（Spec/AC）**、**Commit 说明** 一键模板创建自定义场景，同样享受系统级安全门禁保护。

### 全新重构的 6 域设置中心与三源模型管理

| 模型与服务（`本机内置 · 本机宿主 · 云端服务`） | 润色场景与宿主智能匹配 |
|---|---|
| ![设置窗口：模型与服务页](docs/assets/settings-models-zh.png) | ![设置窗口：润色场景页](docs/assets/settings-polish-zh.png) |

`1090×768` 设置窗口采用 **3 组 6 域侧边栏 + `⌘K` / `Ctrl+K` 全局即时搜索**，告别冗长下拉框与平铺堆砌：

1. **通用** — 全局呼出快捷键、回填键（`Enter` / `Ctrl+Enter`）、可视化主题卡片（*跟随系统 / 浅色 / 深色*）、中英界面语言、各应用记忆偏好管理与临时草稿清理。
2. **听写与翻译** — 麦克风选择、唤起后自动开始听写、启动后台预热语音模型、默认输出三联卡与 `中文 ↔ English` 翻译方向。
3. **润色场景** — 默认润色起点、宿主应用智能匹配开关、2 列预设语义卡片（查看/微调指令、启停显示、新建自定义预设）与折叠式高级提示词。
4. **词库与纠错** — 内置 48 词中英研发热词胶囊预览，以及分栏管理的 **口音与误识别纠错（`常被听成 ⇒ 实际想说`）** 与 **术语与翻译词表（指定译法或原样保留）**。
5. **模型与服务** — 顶部并列展示 **本机硬件并发内存预算进度条** 与 **数据流向隐私状态**，下方按 `语音识别` / `整理与润色` / `翻译` / `本地存储` 四段流水线组织，并用 **`本机内置 | 本机宿主 | 云端服务`** 分段器清晰切换运行来源。
6. **关于与诊断** — 版本信息、后台自动更新检查与下载进度、一键查看完全脱敏的运行诊断快照（绝不含任何口述或输入正文）。

---

## 安装与上手

前往 [**GitHub Releases**](https://github.com/AGIBuild/LiveLingo/releases/latest) 下载对应系统的安装包。

### macOS（Apple Silicon `osx-arm64`，macOS 12+）

下载 `LiveLingo-<version>-osx-arm64.pkg`。

由于安装包暂未使用 Apple Developer ID 证书签名，直接双击会被 macOS Gatekeeper 拦截。推荐在终端一行命令完成安装：

```bash
sudo installer -pkg ~/Downloads/LiveLingo-*-osx-arm64.pkg -target /
```

*（也可以在访达双击 `.pkg`，关闭提示框后前往 **系统设置 → 隐私与安全性** 点击 **仍要打开**。）*

若首次启动 `/Applications/LiveLingo.app` 时遇到系统拦截，可执行以下命令清除隔离属性（或在 **系统设置 → 隐私与安全性** 中允许打开）：

```bash
xattr -dr com.apple.quarantine /Applications/LiveLingo.app 2>/dev/null || true
```

首次运行时，请在 **系统设置 → 隐私与安全性** 中授予 **麦克风**、**辅助功能** 与 **输入监控** 权限，以便录制语音、响应全局快捷键并将文字写回目标应用。

### Windows（`win-x64`，Windows 10 / 11）

1. 下载 `LiveLingo-<version>-win-x64.msi` 并双击安装（当前用户级安装，无需管理员权限）。
2. 若遇到 Windows SmartScreen 提示，点击 **更多信息 → 仍要运行**。
3. Windows 11 已内置 **WebView2**；Windows 10 若尚未安装，请先安装 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/)。
4. 首次听写时按系统提示允许访问 **麦克风**。

> 安装完成后，macOS 与 Windows 均支持通过 [Velopack](https://velopack.io/) 从 GitHub Releases 后台自动检查并静默准备更新。

---

## 四步工作流与全键盘快捷键

1. **随处唤起**：在任意输入框按下 `Ctrl+Alt+T`（可自定义），Composer 浮窗即刻出现在原窗口上方。
2. **开口即录，或粘贴/导入音频**：按 `⌘D`（Windows 为 `Ctrl+D`）开始或结束说话，无需一直按住；开启 *唤起后自动开始听写* 后更是呼出即说。你也可以直接粘贴长文本，或按 `⌘O` 导入 `.wav` 录音生成带时间戳的只读转录时间轴，并按 `⌘S` 导出为 `.txt`、`.md` 或 `.srt` 字幕。
3. **对照、切换与微调**：在右上角 `⋯` 菜单开启 **宽屏对照**（或拖拽右/下边缘、按 `⌘E` 缩放窗口），左右双栏独立滚动对比原话与成稿；随时按 `⌘1`–`⌘5`、`⌘T`、`⌘0` 切换输出形式，或点任意句子的编辑图标修改并一键记入长期口音纠错词表。
4. **按 `Enter` 安全写回**：成稿直接填入你唤起前所在的输入框（仅填入文字，不会误触发直接发送）。如果期间原窗口已关闭，LiveLingo 会安全保留草稿并提示复制，绝不乱敲进其他窗口。

| 操作 | macOS | Windows |
|---|---|---|
| 在任意应用中唤起浮窗 | `Ctrl+Option+T` *（默认）* | `Ctrl+Alt+T` *（默认）* |
| 开始 / 结束听写 | `⌘D` | `Ctrl+D` |
| 写回目标应用 / 换行 / 隐藏浮窗并保留草稿 | `Enter` / `Shift+Enter` / `Esc` | `Enter` / `Shift+Enter` / `Esc` |
| 切换润色场景：AI 任务指令 · 口语顺句 · 得体书面 · 待办 · 汇报 | `⌘1` · `⌘2` · `⌘3` · `⌘4` · `⌘5` | `Ctrl+1` · `Ctrl+2` · `Ctrl+3` · `Ctrl+4` · `Ctrl+5` |
| 切换翻译 / 互换目标语言（`English` ↔ `中文`） | `⌘T` / `⌘L` | `Ctrl+T` / `Ctrl+L` |
| 原话直出（不整理） | `⌘0` | `Ctrl+0` |
| 复制结果 / 清空并新建草稿 / 最近草稿 | `⇧⌘C` / `⌘N` / `⌘R` | `Ctrl+Shift+C` / `Ctrl+N` / `Ctrl+R` |
| 导入 WAV 录音 / 导出（`TXT`、`Markdown`、`SRT`） | `⌘O` / `⌘S` | `Ctrl+O` / `Ctrl+S` |
| 放大或还原窗口 / 打开设置 | `⌘E` / `⌘,` | `Ctrl+E` / `Ctrl+,` |
| 设置页内全局搜索 | `⌘K` | `Ctrl+K` |

---

## 模型阵容与三源引擎架构

点击浮窗顶栏的 **本地 / 云端** 状态胶囊即可随时查看当前窗口每个环节实际调用的模型，底栏状态行也会安静提示实时引擎状态。

### 1. 本机内置模型（离线运行 · SHA256 强校验）

在 **32 GB 推荐硬件基准**（Apple M2+ 或 32 GB Windows 11 PC）下，`ModelAdvisor` 默认让语音识别、整理润色与翻译模型在安全内存预算内协同驻留、零等待切换；同时提供单实例共享的 **35B MoE 旗舰合一模型** 以及适合重负载场景手动降级的轻量模型：

| 处理环节 | 模型 | 下载体积 | 特点说明 |
|---|---|---|---|
| **实时流式识别预览** | `X-ASR` 480 ms 流式（中英）+ `Silero VAD` | ~135 MB | 边说边上屏，零回撤实时预览 |
| **句末精识与录音导入** | `Qwen3-ASR 1.7B`*（默认）* / `0.6B` / `X-ASR Offline` | ~2.4 GB / ~880 MB / ~136 MB | 停顿谷底无损切分 + 二次重识别防复读坍缩保护 |
| **旗舰整理与翻译合一** | `Qwen3.6 35B-A3B` MoE（`IQ4_XS`，每 token 仅激活 3B） | ~17.7 GB | 整理与翻译同选时共用单个 `llama-server` 实例，切换零加载 |
| **文本整理与多场景润色** | `Qwen3.5 9B`*（默认）* / `4B` / `2B`（`Q4_K_M`） | ~5.7 GB / ~2.7 GB / ~1.3 GB | 支持录音期 KV 预热、SSE 流式成稿与门禁单次定向自修 |
| **中英双向专业翻译** | `Index-Translate 9B`*（默认）* / `Hy-MT2 7B` / `Index-Translate 2B` / `Hy-MT2 1.8B` | ~5.8 GB / ~4.6 GB / ~1.3 GB / ~1.1 GB | 专精中英技术互译，高保真保留代码块与术语约束 |
| **本地推理运行时** | `llama.cpp`（`b11980`） | ~16–24 MB | 按需自动拉取并做 SHA256 完整性校验 |

所有内置模型与第三方运行时许可证清单见 [THIRD_PARTY_NOTICES.md](./THIRD_PARTY_NOTICES.md)。

### 2. 本机共享模型宿主（0 额外内存 · 免重复下载）

电脑上已经跑着本地大模型工具？打开 **设置 → 模型与服务 → 本机宿主**，LiveLingo 会并行自动探测本机回环服务：

- 原生支持 **Bionic**（`:1235`）、**LM Studio**（`:1234`）、**Ollama**（`:11434`）、**Llama.app**（`:9931`），以及 `:8080`、`:1337`、`:8000` 或自定义本地端口的 OpenAI 兼容服务。
- 直接复用显存/统一内存中已加载的模型（原生关闭思考链延迟），支持委托宿主下载推荐模型，并强制执行 **`127.0.0.1` / `localhost` 严格回环校验**，确保数据 100% 不出本机。

### 3. 按需云端服务（默认关闭 · 显式授权）

- **云端整理与翻译**：可按环节独立接入 Microsoft Foundry 或任意 `https://` OpenAI 兼容端点；文本环节绝不上传麦克风录音。
- **云端语音识别**：支持一键填入阿里云百炼 **`Qwen-Audio-3.1-ASR`**（`qwen-audio-3.1-asr-flash-message` WebSocket 流式或 `flash` HTTP），支持 P0/P1 分级热词与识别润色直通。

---

## 隐私与安全设计

- **默认完全离线**：除非你在 **设置 → 模型与服务** 中主动配置并确认启用云端环节，语音识别、整理润色与翻译全部在本机完成。
- **严格的云端边界与零静默回退**：API 密钥仅保存在操作系统安全凭据库（macOS 钥匙串 / Windows 凭据管理器），绝不写入配置文件；首次启用或切换云端端点前均会弹窗确认去向，删除端点或修改域名会自动关闭对应云端开关；云端请求失败直接明确报错，**绝不静默改发往其他服务**。
- **经同意才下载，全链路哈希锁死**：本地模型仅在你点击同意后才从原始官方仓库固定版本拉取，并在启用前强制校验 SHA256。
- **数据目录完全独立**：设置、已下载模型与日志统一存放在 `~/Library/Application Support/LiveLingo`（macOS）或 `%LocalAppData%\AGIBuild\LiveLingo`（Windows），升级或重装不会丢失；删除该目录即可彻底清空所有本地数据。
- **零正文日志与内存态草稿**：最近 5 份草稿仅保存在内存中，退出应用即刻销毁；应用偏好（`preferences.json`）只记录应用标识、输出模式与翻译方向；运行日志（`logs/livelingo-*.log`，可通过 `PROBLEM=` 检索窗口几何诊断）只记录窗口尺寸与目标进程名，**永不记录任何你说过或写过的文字**。

---

## 硬件要求与项目状态

- **推荐配置**：搭载 **Apple M2 及更新芯片、32 GB 及以上统一内存** 的 Mac（macOS 12+），或配备 **32 GB 内存与独立显卡** 的 Windows 10/11 PC（同时运行大型任务或内存较小时，可在设置中切换轻量模型或复用本机宿主）。
- **界面渲染**：使用系统原生 WebView（macOS `WKWebView`、Windows `WebView2`）承载内嵌的 Preact + htm 页面，启用严格 CSP Nonce 策略且零外部网络请求。
- **录音导入**：目前支持未压缩 `.wav` 音频导入；`.m4a` / `.mp3` 平台解码器尚在规划中。
- **当前验证进度**：主力在 Apple Silicon（36 GB）真机开发与评测；更广泛的 Windows 硬件矩阵与生产级云端长时压测持续推进中。项目开源许可证尚未最终选定（仓库暂未包含 `LICENSE` 文件，第三方组件许可详见 [THIRD_PARTY_NOTICES.md](./THIRD_PARTY_NOTICES.md)）。

---

## 从源码构建与测试

需安装 [.NET 10 SDK](https://dotnet.microsoft.com/download)，构建脚本基于 [Fallout](https://github.com/Fallout-build/Fallout)：

```bash
dotnet tool restore
dotnet run --project src/LiveLingo.Desktop                        # 开发模式启动桌面端
./build.sh Test                                                   # 运行单元 + 双内核 Web UI 测试、覆盖率与变异测试门禁
./build.sh ProbeTranslation                                       # 真实本地模型翻译端到端探针（会自动下载固定版本模型）
./build.sh ProbeVoice --ProbeCorpus poc/voice-dictation/corpus    # 真实语音识别 + 润色端到端探针
```

工程目录结构、ViewModel 与 Web 桥接规范、打包发布流程详见 [CONTRIBUTING.md](./CONTRIBUTING.md)。

---

## 核心架构与设计文档

- [Composer 浮窗整体重构设计](docs/superpowers/specs/2026-10-31-livelingo-composer-design.md)
- [多场景流式润色与 `FactAnchorGate` 设计规范](docs/superpowers/specs/2026-11-27-multi-scenario-polish-design.md) · [交互原型 v5](docs/superpowers/prototypes/livelingo-ux-v5/README.md)
- [本机共享模型宿主集成与 6 域设置重构设计](docs/superpowers/specs/2026-11-28-local-model-host-integration-design.md) · [交互原型 v6](docs/superpowers/prototypes/livelingo-ux-v6/README.md)
- [中英双语听写、热词预算与口音纠错词库设计](docs/superpowers/specs/2026-11-13-bilingual-dictation-polish-and-glossary-design.md)
- [Qwen-Audio-3.1-ASR 云端语音与分模型优化策略](docs/superpowers/specs/2026-11-22-qwen-audio-3.1-asr-integration-design.md)
- [评测依据：语音听写架构评测](docs/superpowers/specs/2026-10-29-voice-dictation-design.md) · [本地翻译 POC 评测报告](poc/text-translation/REPORT.md)
