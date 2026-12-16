# 地图 XML 错误定位

下文包含故意写错的反例。对照字段和序列化方法区分错误与有效配置。

- 只做地图结构，不做流程
- 只放对象，不接条件和动作
- 不记录关键对象，后续动作无法引用
- 发了信号，但没有对象监听
- 做了出口，但没有激活条件
- 交互完成后没有推进下一阶段
- 把临时对象写进错误数据库
- 把被动机关写成交互对象
- 把主动交互写成陷阱
- 忘记文本双语与 Key 规则

### `stuff=null` 错误（MadeFromStuff 对象必须传材质）

有 `stuffCategories` 的 ThingDef 是 MadeFromStuff 类型，在 `customThings` 中必须指定 `<stuff>`，否则报 `MakeThing error: XXX is madeFromStuff but stuff=null`。

**怎么判断一个 def 是否需要 `<stuff>`**：XML 定义里有 `<stuffCategories>` 标签的就是 MadeFromStuff。常见需要 `<stuff>` 的 CQF 物件：

| defName | 建议材质 |
|---------|---------|
| `QE_Bookshelf` | WoodLog / Steel / Marble |
| `QE_Cabinet` | WoodLog / Steel / Marble |
| `QE_TreasureChest` | WoodLog / Steel / Marble |
| `QE_Crate` / `QE_SomeCrate` | WoodLog / Steel |
| `QE_CellarDoor` | Steel / WoodLog / Marble |
| `QE_Labber` / `QE_LadderDown` | Steel |
| `QE_Sarcophagus` | Marble |

不需要 `<stuff>` 的物件：`QE_Flash`、`QE_Exit`、`QE_SubMap_Burrow`、`QE_PressurePlate`、`CQF_CryptosleepCasket`、`QE_LootBox_Corpses` 等（无 `stuffCategories`）。

```
× 错误：<li Class="QuestEditor_Library.CustomThingData_LootBox">
          <def>QE_Bookshelf</def>
          <position>(23,0,11)</position>
          <!-- 缺少 stuff，报错 -->
        </li>

✓ 正确：<li Class="QuestEditor_Library.CustomThingData_LootBox">
          <def>QE_Bookshelf</def>
          <stuff>WoodLog</stuff>
          <position>(23,0,11)</position>
        </li>
```

### ThingData XML 标签名实战反例

**在 `thingDatas` 中，`<allPositions>` 不是 `<positions>`**

ThingData 的 C# 字段名叫 `allPositions`（`List<IntVec3>`），所以手写 XML 时标签必须用 `<allPositions>`。用 `<positions>` 会无法反序列化。

```
× 错误：<li>
          <def>StandingLamp</def>
          <stuff>Steel</stuff>
          <positions>                       <!-- 字段名不对 -->
            <li>(38, 0, 8)</li>
          </positions>
        </li>

✓ 正确：<li>
          <def>StandingLamp</def>
          <stuff>Steel</stuff>
          <allPositions>                    <!-- 匹配字段名 allPositions -->
            <li>(38, 0, 8)</li>
          </allPositions>
        </li>
```

原理：`ThingData` 的字段定义是 `public List<IntVec3> allPositions`，`SaveToXElement` 写的是 `"allRect"` 和 `"position"`。
- 有 `allRect` 时用 `<allRect>` + `<li>(minX,minZ,maxX,maxZ)</li>`
- 有 `allPositions` 时用 `<allPositions>` + `<li>(x,0,z)</li>`
- 单个位置用 `<position>(x,0,z)</position>`
- 这三个是互斥的：`allRect` > `allPositions` > `position` 优先级（见 `GenStep_CustomMap.cs:361-368`）

### ThingData 的 rotation 格式

ThingData 的 `rotation` 在 `SaveToXElement` 中写为 `rotation.AsInt`（整数 0~3），对应：
- `0` = North
- `1` = East
- `2` = South
- `3` = West

默认是 North（0），不需要写。只有非默认方向才写 `<rotation>1</rotation>`。**不要写成 `(0,0,0)` 这种 IntVec3 格式**。

```
× 错误：<li>
          <def>AncientTerminal</def>
          <position>(55, 0, 8)</position>
          <rotation>(0, 0, 0)</rotation>    <!-- IntVec3 格式，Rot4 不认 -->
        </li>

✓ 正确：<li>
          <def>AncientTerminal</def>
          <position>(55, 0, 8)</position>
          <!-- 默认 North，不写 rotation -->
        </li>

✓ 正确：<li>
          <def>AncientTerminal</def>
          <position>(55, 0, 8)</position>
          <rotation>1</rotation>            <!-- East，整数 0-3 -->
        </li>
```

### XML 注释过多问题

XML 中的注释不会被解析器忽略（RimWorld 的 XML 解析在反序列化阶段会跳过注释，但大量注释会让文件难以维护）。

推荐规则：
- 每个大段只用一行短注释标注即可（如 `<!-- 入口大厅装饰柱 -->`）
- 不要用大段 `=====` 框框注释
- 注释内容用中文，简洁清晰

### LootDataDef 字段名：`loots` 不是 `datas`

`LootDataDef` 的 C# 字段定义是 `public List<LootData> loots`，所以 XML 标签必须用 `<loots>`。用 `<datas>` 会报错 "doesn't correspond to any field in type LootDataDef"。

```
× 错误：<QuestEditor_Library.LootDataDef>
          <defName>MyLoot</defName>
          <datas>                               <!-- 字段名不对 -->
            <li Class="QuestEditor_Library.LootData">...</li>
          </datas>
        </QuestEditor_Library.LootDataDef>

✓ 正确：<QuestEditor_Library.LootDataDef>
          <defName>MyLoot</defName>
          <loots>                               <!-- 匹配字段名 loots -->
            <li Class="QuestEditor_Library.LootData">...</li>
          </loots>
        </QuestEditor_Library.LootDataDef>
```

原理：写任何 CQF Def 时，**先查源码字段名**。字段名就是 XML 标签名。对应关系：
- `DataDefs.cs:12`: `public List<LootData> loots` → `<loots>`
- `DataDefs.cs:16`: `public List<InteractionOperation> interactions` → `<interactions>`

### DialogCondition_Reversal 的单对象格式

`DialogCondition_Reversal` 的 `condition` 字段是单对象（`public DialogCondition condition`），不是列表。它用 `Scribe_Deep.Look` 序列化，XML 中必须把 `Class` 属性直接写在 `<condition>` 元素上，**不能**用 `<li>` 包装。

```
× 错误：<li Class="QuestEditor_Library.DialogCondition_Reversal">
          <condition>
            <li Class="QuestEditor_Library.DialogCondition_Bool">    <!-- 单对象不能有 li 包装 -->
              <boolName>MyBool</boolName>
            </li>
          </condition>
        </li>

✓ 正确：<li Class="QuestEditor_Library.DialogCondition_Reversal">
          <condition Class="QuestEditor_Library.DialogCondition_Bool">  <!-- 直接在 condition 上加 Class -->
            <boolName>MyBool</boolName>
          </condition>
        </li>
```

通用原则：CQF 中所有"单个子对象"的字段（不是列表），都用 `Class` 属性直接写在子节点上：
 - `DialogCondition_Reversal.condition` → `<condition Class="...">`
 - 所有含有单个嵌套对象的字段同理，不要想当然套 `<li>` 列表格式

### DialogCondition_And / DialogCondition_Or 的字段名

`DialogCondition_And` 和 `DialogCondition_Or` 的字段名是 `condition`（单数），不是 `conditions`（复数）。字段定义是 `public List<DialogCondition> condition`（虽然是列表但名称为单数）。

```
× 错误：<li Class="QuestEditor_Library.DialogCondition_And">
          <conditions>                          <!-- 字段名是 condition 不是 conditions -->
            <li Class="QuestEditor_Library.DialogCondition_DatabaseExists">...</li>
          </conditions>
        </li>

✓ 正确：<li Class="QuestEditor_Library.DialogCondition_And">
          <condition>                           <!-- 匹配字段名 condition -->
            <li Class="QuestEditor_Library.DialogCondition_DatabaseExists">...</li>
          </condition>
        </li>
```

注意区别（容易混淆的两对"条件列表"字段）：
- `InteractionOperation.conditions` → `<conditions>`（复数 ✅）
- `InteractionResult.conditions` → `<conditions>`（复数 ✅）
- `DialogCondition_And.condition` → `<condition>`（单数！⚠️）
- `DialogCondition_Or.condition` → `<condition>`（单数！⚠️）

原理：永远以 C# 字段名为准，不要凭感觉加 s。

### CQFAction 字段名实战反例

**`CQFAction_Explosion` 没有 `damageDef` 字段**
```
× 错误：<li Class="QuestEditor_Library.CQFAction_Explosion">
          <radius>2.9</radius>
          <damageDef>Bomb</damageDef>    <!-- damageDef 不存在 -->
        </li>

✓ 正确：<li Class="QuestEditor_Library.CQFAction_Explosion">
          <radius>2.9</radius>
          <amount>30</amount>
          <damage>Bomb</damage>          <!-- 字段名是 damage，不是 damageDef -->
        </li>
```
原理：写 CQFAction 子类 XML 时，**不要靠猜字段名**，必须查源码中 `SaveToXElement` 或 `ExposeData` 的确切写法。
`CQFAction_Explosion` 的三个可写字段是 `damage`（DamageDef）、`amount`（int）、`radius`（float）。
