# 素材来源 / Credits

## 角色（主角 Punk 与环境 NPC）

- **3 Cyberpunk Characters** — by [CraftPix.net](https://craftpix.net/)
- 来源：<https://opengameart.org/content/3-cyberpunk-characters>
- 许可：**OGA-BY 3.0**（使用时必须署名，见 <https://static.opengameart.org/OGA-BY-3.0.txt>）
- 使用范围：`Assets/_Project/Art/Sprites/Player/punk_*.png`（由 `_AssetInbox/slice_punk.py` 从原始 48x48 帧切出，
  取用 Punk 的 idle / run / jump / attack1 / hurt / death 条带）。本项目将头发和裤子调为粉色、上衣调为浅蓝色。
- 环境 NPC：取用同一素材包的 Biker 与 Cyborg 待机帧，裁切并制作窗内变体。

## 音乐

- **Currents** — by [tricksntraps](https://opengameart.org/users/tricksntraps)
- 来源：<https://opengameart.org/content/t-t-free-cyberpunk-pack>
- 许可：**CC0 1.0**（可商用、修改、再分发，无需署名）
- 使用范围：`Assets/_Project/Art/Audio/bgm_neon_currents.ogg`（第二关常驻 BGM，已规范化到 -14 LUFS）。

## 其它

- 刀 / 镰刀 / 血滴 / 刀光 / 蓄力环等像素图由项目内脚本生成：
  `_AssetInbox/gen_scythe.py`、`_AssetInbox/gen_iai_assets.py`、`_AssetInbox/gen_iai_audio.py`
- 早期角色帧（`player_*.png`，已停用）为原型阶段自绘占位。
- `sfx_go_voice.wav` 为本项目生成的「Go!」合成语音，使用 [Kokoro 82M v1.0](https://huggingface.co/hexgrad/Kokoro-82M) 的 `af_sky` 音色。模型权重采用 Apache 2.0 许可。
- 菜单共用 `TiantaiHUDRound-Medium.ttf`，由[霞鹜 975 圆体](https://github.com/lxgw/975Yuan) 派生，采用 SIL OFL 1.1 许可。版权及许可文本位于 `Resources/UI/OFL-LXGW975Yuan.txt`。
