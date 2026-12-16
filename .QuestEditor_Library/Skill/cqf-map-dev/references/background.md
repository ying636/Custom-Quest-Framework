# 地图背景与动态特效

CQF 1.7 的自定义地图背景由 `MapComponent_CustomMapData.background` 管理。背景图本体由 `CustomMapStep_MapBackground` 编辑和应用；动态背景特效已从背景图步骤中拆出，由独立的 `CustomMapStep_BackgroundEffects` 编辑和应用。

核心类型：
- `CustomMapBackgroundData`：保存背景贴图、颜色、透明度、绘制尺寸、偏移、是否为背景地图（`enableTerrainEdges`）以及启用的背景特效 Def 列表。动态特效不再需要单独启用字段，列表非空即可绘制。
- `MapDrawLayer_CQFCustomBackground`：绘制静态背景图，应位于地形下方。
- `SectionLayer_CQFCustomTerrainEdges`：CQF 自己的地形边缘层，由背景数据里的“是否为背景地图”开关控制；读取地形自己的 `spaceEdgeGraphicData`，不要依赖原版只在太空地图启用的 `SectionLayer_TerrainEdges`。
  - `ModExtension_CQFTerrainEdges`：挂在 `TerrainDef` 上的 CQF 地形边缘扩展。目前包含 `drawLoops`，用于决定某个地形是否启用原版机械族/太空平台那种外侧 loop 绘制。普通边缘默认按方向使用 `Flat` / `LoopLeft` / `LoopRight` / `LoopSingle` 贴图，不需要额外开关。
- `CustomMapBackgroundEffectDef`：可扩展的背景特效 Def，描述 worker 类型、贴图、生成间隔、生命周期、尺寸、透明度、速度、旋转、最大粒子数等参数。
- `MapDrawLayer_CQFCustomBackgroundEffects`：动态背景特效绘制层，画在背景图上方、地形下方。
  - 普通地图刷新保留现有 worker 和粒子，只在特效 Def 列表改变时重建；`Regenerate()` 完成后清除 `Dirty`，避免建造、拆除或地形刷新让特效逐帧随机重置。
- `BackgroundEffectWorker`：动态背景特效 worker 基类；新增效果时优先新建 worker + Def，不要把具体效果写死进 `CustomMapBackgroundData`。

全景背景约定：
- 全景背景不要另建独立 CustomMapStep，优先并入 `CustomMapBackgroundData`，用绘制范围区分：`drawScope=Map` 仍按地图尺寸绘制，`drawScope=CameraVisible` 按相机可视范围绘制。
- `CameraVisible` 背景不要走 `MapDrawLayer` 缓存网格生成大静态平面；应在 `MapDrawLayer_CQFCustomBackground.DrawLayer()` 中按当前 `Find.Camera.orthographicSize` 和 `Find.Camera.aspect` 每帧绘制 `MeshPool.plane10`，参考原版 `GravshipRenderer.DrawLayer`。
- 原版地图外灰色区域来自 `MapEdgeClipDrawer.DrawClippers`，执行顺序在 `mapDrawer.DrawMapMesh()` 之后，且使用 `AltitudeLayer.WorldClipper` / `ShaderDatabase.MetaOverlay`。如果要让全景背景显示在地图外，给 `Map.DrawMapClippers` getter 加小范围 Harmony postfix：仅当当前地图背景 `Enabled && DrawOnCameraVisibleArea` 时返回 `false`。
- 避免把一张纹理极端拉伸成大静态平面。`CameraVisible` 背景应支持 `fitMode`：`Tile` 平铺、`Stretch` 单张拉伸、`Cover` 单张等比覆盖并裁切边缘。`Tile` 是平铺模式的默认值；整张星图类背景用 `Cover`。
- `Tile` 模式用 `texture.wrapMode=Repeat`，按可视宽高 / tileSize 设置 `material.mainTextureScale`，并按相机世界坐标设置 `mainTextureOffset`，这样移动相机时背景连续平铺。`Stretch/Cover` 用 `Clamp`；`Cover` 根据贴图宽高比与相机宽高比计算 UV scale/offset，保证不变形。
- Quest 星图背景示例：`<drawScope>CameraVisible</drawScope>` + `<fitMode>Cover</fitMode>`。
- `MapDrawLayer_CQFPanoramaLighting` 统一续绘 CameraVisible 全景外围的原版光照，仅处理 `Enabled && DrawOnCameraVisibleArea`，包括 `texPath=UI/Null`、实际画面来自其他绘制层的背景。原版覆盖边界是 `x=-200..map.Size.x+200`、`z=-200..map.Size.z+200`；只补当前可见范围减去此矩形的部分，不重复覆盖。子 Mod 不再另加外围补光层。材质、分区、性能及实机验证见 [全景背景外围光照](map-background-lighting.md)。
内置背景特效：
- `CQF_BackgroundEffect_BlinkStars`：闪烁星辰。
- `CQF_BackgroundEffect_Meteors`：流星。

贴图约定：
- 动态背景特效贴图放在 `Textures/Effect/MapBackgroundEffects/...`，Def 路径写作 `Effect/MapBackgroundEffects/...`，不要再放到 `Textures/UI` 下，也不要额外加 `CQF` 中间目录。
  - 星空背景与星星、流星等特效贴图分开管理。复用已有背景，避免重复复制。
- 资源路径使用英文目录/文件名，避免拼音作为 defName；defName 使用英文语义名。

背景地图地形约定：
  - `QE_EtherealVoid` 是纯透明虚无地形，贴图使用 `UI/Null`，用于露出底下背景；不要把它改成不透明。它应像深水/太空一样不可通行，使用 `passability=Impassable`、较高 `pathCost`，且不要给 Light/Medium/Heavy 等普通承载 affordances。
- `QE_Null` 和 `QE_EtherealVoid` 都应避免污染贴图露出，污染贴图使用 `UI/Null`，并按需要设置不可污染。
  - 星空背景与星星、流星等特效贴图分开管理。复用已有背景，避免重复复制。
  - 透明地形如果要按贴图 alpha 显示，应使用透明类 shader；琉璃当前使用 `customShader=Transparent`，并使用 `edgeType=Hard` 避免 `TerrainFadeRough` 的噪声遮罩导致斑点。
  - CQF 地形边缘默认只有南侧/底边使用厚的 `Flat` 贴图，北/西/东侧使用 `LoopSingle` / `LoopLeft` / `LoopRight` 这些独立方向贴图；不要把厚底边贴图旋转过去画其他三边。有特殊需求时直接替换对应方向贴图。
  - `ModExtension_CQFTerrainEdges.drawInnerCorners` 默认开启。琉璃使用四向独立边框，且现有 `CornerInner` 是整格 L 形贴图，因此设为 `false`，避免凹角向地板内部伸出多余横线和竖线；不改变其他地形的默认值。
  - `SectionLayer_CQFCustomTerrainEdges` 会把 `QE_Null` / `QE_EtherealVoid` 当作背景空地处理，从而让相邻的 `spaceEdgeGraphicData` 地形能显示边框。
  - loop 边缘不是背景地图全局开关，而是 `TerrainDef` 级接口。需要机械族/太空平台外沿效果时，在地形上添加：
```xml
<modExtensions>
  <li Class="QuestEditor_Library.ModExtension_CQFTerrainEdges">
    <drawLoops>true</drawLoops>
  </li>
</modExtensions>
```
不需要外沿 loop 的地形不要加该扩展，避免出现离开平台的额外长线。

扩展原则：
- CQF 是框架，背景特效系统必须 Def 驱动。
- 新增背景特效时，优先添加一个 `BackgroundEffectWorker_xxx` 和一个 `QuestEditor_Library.CustomMapBackgroundEffectDef`。
- 流星贴图默认按“尖端方向朝上”使用；当前 `Meteor1..5.png` 已做过文件级上下翻转来匹配这个约定。`BackgroundEffectWorker_Meteor` 里随机到的角度应同时代表显示旋转和尖端移动方向，移动方向使用 `Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward`，不要再用额外的 `angle - 90` 之类偏移硬凑视觉方向。默认流星 Def 可使用 `rotationRange=0~360`，让地图四条边外侧都有机会生成流星，并按尖端方向穿过地图。流星生命周期应按地图对角线、边界留白和速度动态计算，确保能走完整张地图；默认尺寸较小，当前 `scaleRange=0.67~1.5`。
- 不要直接使用原版 `Fleck/Mote` 做地图背景，因为它们通常位于地图表面视觉层，不适合“只在透明地形下露出”的背景效果。
- 可参考原版 `MapDrawLayer_OrbitalDebris` 的全景背景绘制结构，但不要复用其 Odyssey/太空地图限制。
