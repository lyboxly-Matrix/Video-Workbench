# 视频工作台

在 Windows 上为同一条视频准备抖音、小红书、微信视频号和快手的文案与封面，跟踪每个平台的发布状态和作品表现。

**[下载 Windows x64 版](https://github.com/lyboxly-Matrix/Video-Workbench/releases/latest/download/Video-Workbench.exe)** · [版本记录与校验文件](https://github.com/lyboxly-Matrix/Video-Workbench/releases) · [封面设计](#封面设计)

![发布页，左侧预览作品，右侧选择平台、编辑文案和封面](preview/publish.png)

## 发布一条视频

1. 将视频拖入窗口，勾选发布平台。输入通用标题、描述和话题。需要单独修改时，从「通用文案」下拉框选择平台，勾选「独立编辑」。
2. 点击「设计封面」，选择通用封面或为当前平台单独排版。
3. 在「发布助手」中选择手动发布，或试用「上传并填表」。确认上传后，视频可能立即传到所选平台。首次使用需在各平台登录。
4. 把封面缩略图拖到网页的封面区域，或复制封面路径。核对账号、文案、话题和裁切后，在官方网页确认发布。

浏览器辅助功能已通过本地模拟表单测试，尚未在四个平台的真实账号上验证。平台页面变动后可能需要手动操作。若上传中断，先查看官方后台，再决定是否重试。

## 封面设计

用时间轴选取视频画面，或直接导入本地图片。拖动画面调整构图，用滚轮缩放。可设置主副标题、字号、颜色和位置，保存后仍可继续编辑。

![封面编辑器，左侧为视频截帧与成图预览，右侧为比例和文字设置](preview/cover.png)

| 比例 | 导出 JPG 尺寸 |
| --- | --- |
| 3:4 | 1080 × 1440 |
| 9:16 | 1080 × 1920 |
| 1:1 | 1080 × 1080 |
| 16:9 | 1920 × 1080 |

## 作品与数据

在「作品管理」中记录各平台的状态和作品链接，在「数据统计」中手动录入播放、点赞、评论、分享和收藏数。可按作品、平台或发布状态筛选，再导出 CSV。统计采用最近录入的累计值，空白指标不计入合计。当前版本没有自动同步平台数据。

![紫夜雪林主题下的统计页](preview/stats.png)

## 运行与构建

将 EXE 放到可写目录后双击启动。右上角可切换四款极光背景和微动强度。使用 Ctrl+O 导入视频，Ctrl+S 保存草稿。

| 功能 | 环境 |
| --- | --- |
| 桌面工作台 | Windows x64、.NET Framework 4.8 |
| 视频截帧 | 安装 [FFmpeg](https://ffmpeg.org/)，将 ffmpeg 和 ffprobe 加入 PATH |
| 浏览器辅助上传 | Microsoft Edge、Python 3.11 和 [Playwright](https://github.com/microsoft/playwright-python)。将 Python 目录加入 PATH，再运行 `python -m pip install playwright==1.60.0` |

在仓库根目录打开 PowerShell，运行以下命令即可从源码构建。脚本调用系统的 .NET Framework C# 编译器，默认生成 `src\bin\视频工作台.exe`。若目标文件已存在，可用 `-OutDir` 指定新目录。

```powershell
.\src\build.ps1
```

### 本地数据

程序在 EXE 旁的「工作台数据」目录保存文案、原视频路径、封面和记录。导入保留原文件，按路径去重。浏览器助手为各平台分别保存登录环境，和默认浏览器相互独立。请勿公开或分享此目录。升级前关闭程序，保留该目录并替换 EXE。

### 参考与致谢

四款极光场景来自 [Flash Music](https://github.com/lyboxly-Matrix/Flash-Music)。发布流程参考了 [social-auto-upload](https://github.com/dreammis/social-auto-upload) 和 [MultiPublish](https://github.com/whut09/MultiPublish) 的公开说明。Playwright 采用 [Apache-2.0](https://github.com/microsoft/playwright-python/blob/main/LICENSE) 许可，由用户按需安装。请仅上传有权分发的内容。
