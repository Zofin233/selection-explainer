# 划词解释

一个独立 Windows 托盘工具。选中文字后按 `Ctrl+Alt+Q`，在独立窗口中流式查看 AI 解释。

## 运行

1. 启动 `SelectionExplainer.exe`，程序驻留系统托盘。
2. 打开托盘菜单中的“设置”。如果托盘图标被系统折叠，也可以运行 `SelectionExplainer.exe --settings` 直接打开设置。
3. 选择 Kimi、DeepSeek、OpenAI 或自定义服务，填写接口地址、模型名和 API Key。
4. 点击“测试连接”，成功后保存。
5. 在记事本或浏览器中选中文字，按快捷键。

API Key 使用当前 Windows 用户的 DPAPI 加密保存。只有按快捷键时，选中文本才发送给所选模型服务；上下文同样只在此时发送，不写入历史或日志。接口调用可能产生服务商费用。

## 操作

- `Esc`：关闭解释窗口。
- 复制：复制当前 Markdown 回答；剪贴板被占用时会有限重试，仍失败则显示提示。
- 重新生成：对同一段选中文本重新请求，并沿用首次读取的上下文快照。
- 自动上下文：默认附带当前段落及前后各一段，前后文分别最多 1000 个 UTF-16 代码单元，边界不会拆开代理对；可在设置中关闭。段内和相邻段落均参与上下文读取，读取阶段即限制长度，段落边界和超长内容按上述规则处理。
- 不支持上下文读取时，只解释选文。
- 完成状态会显示“已附加上下文”或“上下文已截取”。

## 限制

- 不支持密码框。
- 管理员权限程序、自绘界面和部分 PDF 阅读器可能无法读取选文。
- 剪贴板兜底会短暂模拟 `Ctrl+C`，并尝试恢复原剪贴板对象。
- 首版不包含悬浮按钮、连续追问、翻译和历史记录。

## 构建与测试

```powershell
dotnet test SelectionExplainer.sln
dotnet publish src/SelectionExplainer/SelectionExplainer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/SelectionExplainer
```

## 实测记录

本轮使用本地 OpenAI 兼容 mock（`127.0.0.1:18765`）和任意非空测试 Key，未索取或使用真实 API Key。

- 环境：Windows `10.0.26300.9974`；`win-x64` 自包含单文件发布成功，EXE 实际存在。
- 自动化测试：45 项通过，0 项失败，0 项跳过。
- 下述“通过”仅指实际执行的记事本与 mock 场景；自动化测试不替代真实窗口结论。

### 已观察成功

- 记事本正常三段：选择中段 `TARGETWORD` 后，mock 请求同时包含前段的 `ALPHA`、选文和后段的 `OMEGA`；窗口显示“解释完成 · 已附加上下文”。
- 记事本边界与截取：段内、段首、段尾、整段以及超长相邻段落的真实窗口复验均通过；这些场景只读取当前段及前后各一段，未包含更外层段落，超长前后文分别保留最靠近选文的 1000 字。
- 跨段终点在下一段段首：选择 `P1 TARGETWORD` 及其段落换行后，真实请求的前文为 `OUTER_BEFORE`，后文仅为 `P2 OMEGA`，未包含再后一段 `OUTER_AFTER`。
- 有界长段读取：在两条 20000 字相邻段落之间选择 `TRUNCWORD`，真实 mock 请求的前后文均为 1000 字，前文以“中段开头”结尾，后文以“中段结尾。”开头。
- 重新生成：首次请求与重新生成请求的用户消息逐字一致，沿用首次上下文快照。
- 关闭上下文：两条重复触发的请求均为旧版 `请解释以下原文：\n\nTARGETWORD` 格式，不含上下文区块。
- Chrome 相邻段落：独立测试窗口中出现解释窗口，mock 请求同时包含 `ChromeBefore ALPHA`、`BROWSERWORD`、`tail` 和 `ChromeAfter OMEGA`。该轮未读取到 Chrome 解释窗口的最终 UIA 状态文案，因此不以此声称已观察其完成状态。

### 本轮未实测

Kimi、DeepSeek、OpenAI 真实服务；Chrome 以外的浏览器；Word、PDF 和其他第三方应用；一般剪贴板兜底成功及恢复成功的 GUI 场景；真实剪贴板被占用时的 GUI 成功恢复；开机启动；系统托盘图标、菜单和退出命令的实际点击；空选文、密码框、无效 Key、断网、请求取消和屏幕边缘场景。
