# 剑阁风云：三国战略塔防 — GitHub Pages & Unity WebGL 发布与维护指南

本仓库自带 **免 Unity Hub / 免 AI 即可浏览器直玩** 的《剑阁风云》网页版（位于 `docs/` 目录），同时预留了 **Unity 3D WebGL 升级通道** 与 **GitHub Actions 自动发布**。

---

## 1. 首次推送到 GitHub 并开启在线游玩网址

在项目根目录打开 PowerShell 运行：

```powershell
cd "C:\Users\MY ACER\Downloads\Jiange-ThreeKingdoms-TD"

# 1. 初始化并绑定你的 GitHub 仓库
git init
git branch -M main
git remote add origin https://github.com/XiaKe0526/Jiange-ThreeKingdoms-TD.git

# 2. 创建推荐的 .gitignore（已在根目录提供）并提交推送
git add .
git commit -m "Release Jiange Three Kingdoms TD + Playable GitHub Pages Web Edition"
git push -u origin main
```

随后在 GitHub 网页打开仓库 **Settings → Pages**：
- **Source** 选择 **GitHub Actions**（或 `Deploy from a branch` → `main` / `/docs`）。
- 等待约 1 分钟部署完成后，所有朋友（无需安装 Unity Hub 或 AI）即可直接访问游玩：
  👉 **https://xiake0526.github.io/Jiange-ThreeKingdoms-TD/**

---

## 2. 日常如何轻松维护与更新网站？

- **调整关卡、武将数值、兵种克制或 UI**：直接编辑 `docs/game.js`、`docs/style.css` 或 `docs/index.html`。
- **更新了 Unity 里的音效、配音或武将立绘**：运行一条命令自动同步压缩成轻量网页素材：
  ```powershell
  python Tools/sync_web_assets.py
  ```
- **发布更新**：
  ```powershell
  git add docs/
  git commit -m "Update balance / web assets"
  git push
  ```
  GitHub Actions（`.github/workflows/deploy-pages.yml`）会在推送后自动刷新线上网页。

---

## 3. 进阶：一键升级为 Unity 3D WebGL 版（支持 GitHub Pages / Unity Play）

当前本机 Unity 6 仅安装了 Windows 打包模块。如果你想把完整 3D 场景直接发布到网页：

1. 打开 **Unity Hub → Installs → `6000.6.12f1` 右上角齿轮 → Add Modules**，勾选安装 **WebGL Build Support**。
2. 打开本 Unity 工程，点击顶部菜单：
   **`JiangeTD → 4. Build WebGL for GitHub Pages (docs/unity-webgl)`**
3. 打包完成后直接 `git add docs/unity-webgl && git commit -m "Add Unity 3D WebGL build" && git push`。
4. 网页版顶部会自动检测到 `docs/unity-webgl/` 并点亮 **「启动 Unity 3D WebGL 版」** 按钮！
5. 也可以在 Unity 内安装 **WebGL Publisher** 插件，直接一键发布到 **Unity Play (play.unity.com)** 分享链接。
