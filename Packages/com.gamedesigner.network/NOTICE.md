# GDNet runtime

Thanks to the GDNet contributors. This is an adapted subset of https://gitee.com/leng_yue/GameDesigner at a6e2e98af16f75e6557b1a6ee3562245f75489c8, distributed under the included MIT license. Original source notices are retained.

The embedded package contains shared runtime dependencies and TCP and UDP/GCP clients and servers from Network/Gcp~, and KCP clients, servers and the C# kernel from Network/Kcp~. It excludes the bundled UniTask, GameCore, MVC, other optional transports, editor tools, examples and unrelated helpers. GameDesignerInUnity references this project's UniTask and is explicitly referenced by MyFrameWork. The embedded Microsoft System.Runtime.CompilerServices.Unsafe (assembly version 6.0.0.0, MIT) is shared by editor and player. Unity MCP's NuGet resolver detects this provider and excludes its own editor copy. Preserve link.xml for IL2CPP.

The standalone .NET server compiles the same sources with SERVER and SERVICE defined. Local changes include explicit loopback binding by default, handling UDP handshakes separately from data, refreshing the peer key on reconnect, initializing client socket settings, closing without a Unity thread sleep on terminal reconnect failure, and cleaning up pooled packets and network threads. GCP and KCP synchronize transport cleanup with in-flight work.

The embedded runtime schedules timed callbacks through `TimerManager.Schedule.AddSchedule` and cancels them with `RemoveSchedule`. It omits the upstream `Net.Event.EventSystem`, `Net.Event.TimerEvent`, `Net.System.ThreadManager` and `TimerManager.Invoke` APIs. Conditional callbacks return `true` to repeat and `false` to stop.

The upstream state machine and singleton helpers stay in the non-auto-referenced GDNet assembly for compatibility. `HotUpdate` does not reference this assembly. Game code uses the framework services and MonsterLove state machine.

The upstream KCP port credits [skywind3000/kcp](https://github.com/skywind3000/kcp). See [LICENSE-KCP.md](LICENSE-KCP.md). This integration passes a managed output delegate through update and flush, removes unused function-pointer hooks, and shares one channel implementation between peers. This avoids native callback handles and indirect function-pointer calls in Unity. The low-level kernel API differs from upstream. Use the GDNet transports.
