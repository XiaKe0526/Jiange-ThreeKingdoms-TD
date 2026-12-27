# 剑阁风云：音频、BGM（Lyria）、音效（SFX）与 20 名将配音素材清单

> **即插即用机制（已接入 `AudioManager.cs`）**：
> 只要把生成或录制好的 `.wav` / `.ogg` 文件按以下路径放入 `Assets/Resources/Audio/`，无需改任何代码即可自动生效：
> - 战斗音效支持自动随机变体：`sfx_arrow_shot_01` ~ `_04`、`sfx_heavy_sword_01` ~ `_04`、`sfx_melee_clash_01` ~ `_04`、`sfx_arrow_hit_01` ~ `_04`
> - 破门后自动切换高潮配乐：`Assets/Resources/Audio/bgm_jiange_climax.wav`
> - 20 位武将技能配音自动触发 + BGM 自动闪避（Ducking）：`Assets/Resources/Audio/Voice/vo_<general_id>.wav`

---

## 一、三国题材背景音乐（BGM — 推荐使用 Lyria 生成）

| 目标文件路径 | 场景用途 | 建议时长 | 推荐 Lyria Prompt（英文效果最佳） |
| :--- | :--- | :--- | :--- |
| `Assets/Resources/Audio/bgm_jiange_war.wav` | 常规攻防战斗（替换现有 16s 循环） | 60–90s 无缝循环 | `Epic ancient Chinese Three Kingdoms war soundtrack, fierce zhangu war drums, dramatic erhu lead melody, rapid pipa tremolo, deep brass war horns, dark cinematic sandstorm battlefield mood, D minor pentatonic, 124 BPM, orchestral strings, instrumental only, seamless loop` |
| `Assets/Resources/Audio/bgm_jiange_climax.wav` | **城门告破后**终极剑阁死战（自动切换） | 60–90s 无缝循环 | `Intense climactic ancient Chinese siege battle soundtrack, thunderous taiko and zhangu drums, soaring heroic erhu and suona accents, driving low cello ostinato, relentless urgent tempo 142 BPM, epic Three Kingdoms last stand, dark brass swells, no vocals, seamless loop` |
| `Assets/Resources/Audio/bgm_jiange_prep.wav` | 战前排兵布阵（可选扩展） | 45–60s 无缝循环 | `Atmospheric ancient Chinese war camp preparation music, solo guqin plucking, mournful xiao bamboo flute, distant soft war drum heartbeat, arid desert pass wind ambience, D minor pentatonic, 78 BPM, tense strategic calm, instrumental only` |
| `Assets/Resources/Audio/sfx_victory.wav` | 守方胜利结算 | 3–5s | `Triumphant ancient Chinese imperial victory fanfare, bronze bianzhong bells, resonant gong hit, heroic erhu ascending cadence, victorious war drums` |
| `Assets/Resources/Audio/sfx_defeat.wav` | 剑阁失守战败结算 | 3–5s | `Tragic ancient Chinese battlefield defeat stinger, solitary mournful erhu descending phrase, hollow low gong fade out, desolate wind` |

---

## 二、写实战斗音效（SFX — 推荐使用 ElevenLabs SFX / Stable Audio / 拟音库）

| 目标文件路径（支持 `_01`~`_04` 多变体） | 用途 | 推荐 Prompt / 声音设计要点 |
| :--- | :--- | :--- |
| `Assets/Resources/Audio/sfx_arrow_shot_01.wav` ~ `_04.wav` | 弓箭齐射 | `Ancient wooden recurve bow string twang release followed by sharp whistling arrow whoosh flying through dry wind, crisp realistic foley, 0.4s` |
| `Assets/Resources/Audio/sfx_arrow_hit_01.wav` ~ `_04.wav` | 箭矢命中 | `Heavy medieval arrow piercing wooden tower shield and iron lamellar armor with dull thud impact, short punchy foley, 0.25s` |
| `Assets/Resources/Audio/sfx_heavy_sword_01.wav` ~ `_04.wav` | 重剑 / 大刀 / 骑兵斩击 | `Heavy Chinese broadsword and guandao blade wind whoosh crashing into heavy steel lamellar armor, deep metallic clang with weighty bass impact, 0.5s` |
| `Assets/Resources/Audio/sfx_melee_clash_01.wav` ~ `_04.wav` | 步兵刀盾枪矛交锋 | `Ancient Chinese steel sword and spear clashing against iron-rimmed wooden shield, bright metallic ring and grit, 0.35s` |
| `Assets/Resources/Audio/sfx_ram_hit_01.wav` ~ `_03.wav` | 攻城冲车撞击城门 | `Massive iron-capped wooden battering ram slamming into thick fortress timber gates, thunderous sub-bass wood boom, creaking hinges and falling dust, 1.0s` |
| `Assets/Resources/Audio/sfx_gate_shatter.wav` | 城门 10 击告破崩塌 | `Giant wooden and stone city gate exploding and collapsing inward, shattering timber beams, tumbling masonry boulders, massive bass rumble, 3.0s` |
| `Assets/Resources/Audio/sfx_wei_charge_shout.wav` | 破门后曹魏全军呐喊冲锋 | `Ancient bronze war horn blast followed by hundreds of fierce Chinese soldiers roaring battle charge cry in a mountain canyon, cinematic war ambience, 2.8s` |

---

## 三、20 位三国名将释放技能配音台词表（`Assets/Resources/Audio/Voice/`）

> **录制 / AI 语音（TTS）处理建议**：
> 1. 导出格式：`44100Hz`、`16-bit`、单声道或立体声 `.wav`，响度统一归一化至 `-14 LUFS` 左右，开头裁掉静音（< 30ms 延迟，确保技能点击瞬间出声）。
> 2. 后期加 **15%–20% 峡谷/山谷混响（Canyon Reverb）** + 轻微中低频激励（200Hz +2dB），听感会立刻有《真·三国无双》/《三国志》大将战场怒喝的气势。

### 蜀汉十将（Shu Han）

| 武将 | 放置路径 | 技能名 | 建议中文配音台词 | 声线与演绎指导 |
| :--- | :--- | :--- | :--- | :--- |
| 关羽 | `Audio/Voice/vo_shu_guanyu.wav` | 过关斩将 | 「青龙偃月，过关斩将！」 | 浑厚沉稳中年男低音，威严霸气，尾音铿锵有力 |
| 张飞 | `Audio/Voice/vo_shu_zhangfei.wav` | 当阳喝断 | 「燕人张翼德在此——当阳喝断！」 | 粗犷狂放烟嗓怒吼，极具爆发力与震慑感 |
| 赵云 | `Audio/Voice/vo_shu_zhaoyun.wav` | 七进七出 | 「常山赵子龙，七进七出！」 | 清朗英挺青年武将音，果决迅猛、气势如虹 |
| 诸葛亮 | `Audio/Voice/vo_shu_zhugeliang.wav` | 火烧赤壁 | 「东风已至——火烧赤壁！」 | 温润儒雅而暗藏锋芒的中年谋士音，从容落定 |
| 马超 | `Audio/Voice/vo_shu_machao.wav` | 铁骑驱驰 | 「西凉铁骑，随我踏平敌阵，杀！」 | 凌厉炽热青年男声，带西凉悍勇杀伐之气 |
| 黄忠 | `Audio/Voice/vo_shu_huangzhong.wav` | 百步穿杨 | 「老夫宝刀未老——百步穿杨！」 | 苍劲豪迈老将洪钟嗓音，沉着拉弓后一声爆喝 |
| 姜维 | `Audio/Voice/vo_shu_jiangwei.wav` | 义胆雄心 | 「死守剑阁，寸土不让！」 | 坚毅赤诚青壮年统帅音，悲壮而决绝 |
| 魏延 | `Audio/Voice/vo_shu_weiyan.wav` | 奇兵绝道 | 「奇兵绝道，斩尽曹贼！」 | 冷峻狠厉沙哑男声，凶悍果断 |
| 庞统 | `Audio/Voice/vo_shu_pangtong.wav` | 连环火计 | 「铁索连环，尽数化为灰烬吧！」 | 桀骜不羁带几分狂气的谋士音，语尾微扬 |
| 法正 | `Audio/Voice/vo_shu_fazheng.wav` | 以逸待劳 | 「以逸待劳，全军固守，固若金汤！」 | 冷静锐利中年文臣音，条理清晰极具号召力 |

### 曹魏十将（Cao Wei）

| 武将 | 放置路径 | 技能名 | 建议中文配音台词 | 声线与演绎指导 |
| :--- | :--- | :--- | :--- | :--- |
| 曹操 | `Audio/Voice/vo_wei_caocao.wav` | 天下归心 | 「孤之铁骑所向——天下归心！」 | 雄浑霸道枭雄男低音，居高临下、睥睨天下 |
| 张辽 | `Audio/Voice/vo_wei_zhangliao.wav` | 突袭逍遥 | 「张文远在此，全军突袭！」 | 干练凌厉悍将音，疾如雷霆 |
| 司马懿 | `Audio/Voice/vo_wei_simayi.wav` | 鹰视狼顾 | 「鹰视狼顾……尔等皆入吾彀中！」 | 低沉阴鸷老谋深算声线，前半冷笑、后半压迫 |
| 夏侯惇 | `Audio/Voice/vo_wei_xiahoudun.wav` | 拔矢啖睛 | 「父精母血，拔矢啖睛，受死！」 | 刚烈暴怒沙哑猛将音，满溢血性 |
| 许褚 | `Audio/Voice/vo_wei_xuchu.wav` | 裸衣血战 | 「虎痴许仲康在此，裸衣血战！」 | 憨猛洪亮低沉巨汉吼声，力拔山兮 |
| 典韦 | `Audio/Voice/vo_wei_dianwei.wav` | 古之恶来 | 「古之恶来，谁敢上前一步！」 | 粗豪威猛沉重低音，如铁塔般不可撼动 |
| 夏侯渊 | `Audio/Voice/vo_wei_xiahouyuan.wav` | 虎步关右 | 「虎步关右，神速破敌！」 | 迅疾爽朗中青年将军音，干脆利落 |
| 徐晃 | `Audio/Voice/vo_wei_xuhuang.wav` | 长驱直入 | 「大军整肃，长驱直入！」 | 沉稳刚正军纪严明将领音，字正腔圆 |
| 张郃 | `Audio/Voice/vo_wei_zhanghe.wav` | 巧变善阵 | 「巧变善阵，兵贵神速！」 | 从容优雅而锐利的中年名将音 |
| 郭嘉 | `Audio/Voice/vo_wei_guojia.wav` | 十胜十败 | 「十胜十败，此战早已算无遗策！」 | 清俊潇洒青年奇才音，胸有成竹、轻描淡写 |
