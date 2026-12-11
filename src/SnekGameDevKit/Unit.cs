namespace SnekGameDevKit;

/// <summary>
/// 单位值（unit）：表示"这个表达式确实求值了，但不产出结果"。
/// <para>
/// 用于让 <c>switch</c> <b>表达式</b> 承载纯副作用分支：表达式要求所有 arm 有公共类型，
/// 而 <c>void</c> 不能作为表达式类型，于是用一个"只有一个值、零信息量"的类型占位。
/// </para>
/// </summary>
/// <remarks>
/// <para><b>为什么需要它</b></para>
/// <list type="bullet">
///   <item>
///     <b>编译期穷尽性只有表达式能给</b>：对 <c>closed</c> 类型（C# 封闭层级）做分派时，
///     <c>switch</c> <b>表达式</b>漏掉某个 case 会报 CS8509（跨程序集同样生效），
///     <c>switch</c> <b>语句</b>则不给任何诊断 —— 漏掉的 case 在运行期被静默跳过。
///     想"去掉 <c>default: throw</c> 兜底又保住编译期检查"，就必须把语句改写成表达式。
///   </item>
///   <item>
///     <b>表达式不接受 void</b>：语句版里 <c>case A: DoWork(); break;</c> 的 <c>DoWork()</c> 没有值，
///     表达式版 <c>A =&gt; DoWork()</c> 却要求它返回点什么。让这类"只有副作用"的方法返回
///     <see cref="Unit"/> 即可两全：语义上仍是"没有结果"，语法上满足公共 arm 类型。
///   </item>
/// </list>
/// <para><b>为什么是这个形态</b></para>
/// <list type="bullet">
///   <item>
///     <b>比 <c>int</c>/<c>bool</c> 精确</b>：返回值本就不该被读、被比较。用占位类型，"这里没有值"
///     是类型事实；用 <c>return 0;</c> 只是口头约定（写起来更省，但读的人得猜这个 0 是状态码、计数还是标点）。
///   </item>
///   <item>
///     <b>比 <c>Action</c> 廉价</b>：不产生闭包与委托分配，也不需要 <c>() =&gt; Fn()</c> 的包装噪音，
///     以及收尾那次 <c>action()</c> 调用（<c>Action</c> 的意图确实更直白，属于另一种取舍）。
///   </item>
///   <item>
///     <b>用空 <c>readonly struct</c></b>：全进程只有 <c>default</c> 这一个值 —— 不能 <c>new</c>、
///     不能被继承、也无法构造出"第二个单位值"，"单一值"是类型事实而非约定；同时零堆分配，
///     <see cref="Value"/> 直接返回 <c>default</c>，不涉及静态初始化顺序。
///   </item>
/// </list>
/// <para><b>不适用</b>：需要真实结果的表达式 —— 直接返回结果类型；只有"求值即完成"的分派才该用它。</para>
/// <para><b>用法</b></para>
/// <list type="bullet">
///   <item>产生副作用的方法保持"void 语义"，末尾 <c>return Unit.Value;</c>；调用方不应读取这个返回值。</item>
///   <item>分派点用丢弃赋值 <c>_ = subject switch { ... };</c>。写成 <c>var x = ...</c> 会得到未使用变量
///     （IDE0059），而且名字容易让读者误以为"这里什么都没做"。</item>
///   <item>arm 的数量、顺序与 <c>when</c> 守卫和语句版完全一致，只是把 <c>case P: body; break;</c>
///     换成 <c>P =&gt; body</c>。</item>
///   <item>值类型没有实例身份：任意两个 <see cref="Unit"/> 都相等，不要用 <c>ReferenceEquals</c> 之类的身份判断。</item>
///   <item>类型按程序集区分：把本类型复制进另一个程序集后，那是另一个不同的类型，不能互相赋值；
///     本类型无任何依赖，按需复制即可。</item>
/// </list>
/// <example>
/// <code>
/// // 一个只有副作用、没有结果值的可区分联合
/// public closed record Command;
/// public sealed record Save(string Path) : Command;
/// public sealed record Reload : Command;
///
/// // 语句版：编译器不检查穷尽性，只能靠兜底 throw 挡住漏掉的 case
/// void Execute(Command command)
/// {
///     switch (command)
///     {
///         case Save save:
///             SaveToDisk(save.Path);
///             break;
///         case Reload:
///             ReloadFromDisk();
///             break;
///         default:
///             throw new UnreachableException();
///     }
/// }
///
/// // 表达式版：漏 case 直接 CS8509 编译失败；副作用方法返回 Unit 以满足公共 arm 类型
/// void Execute(Command command)
/// {
///     _ = command switch
///     {
///         Save save => SaveToDisk(save.Path),
///         Reload => ReloadFromDisk(),
///     };
/// }
///
/// // 方法对外仍是"没有结果"，只是为了满足表达式而返回单位值
/// Unit SaveToDisk(string path)
/// {
///     // ...副作用
///     return Unit.Value;
/// }
/// </code>
/// </example>
/// <para><b>备选与取舍</b>：<c>switch</c> 语句 + <c>default: throw new UnreachableException()</c>
/// （不引入新类型，但留一条兜底，且语句本身不检查穷尽性）；<c>Action</c> 闭包
/// （意图直白，但每个 arm 一次闭包与委托分配）；<c>int</c> 占位（<c>return 0;</c> 最省，语义只能靠约定）。</para>
/// </remarks>
public readonly struct Unit
{
    /// <summary>唯一的单位值；值类型没有实例身份，取到的任何 <see cref="Unit"/> 都相等。</summary>
    public static Unit Value => default;
}
