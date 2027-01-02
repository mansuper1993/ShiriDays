# 拾日 Android 版

[下载拾日 1.5.1 Android 安装包](https://github.com/mansuper1993/ShiriDays/releases/download/android-v1.5.1/ShiriDays-1.5.1-Android.apk) · [查看发布说明](https://github.com/mansuper1993/ShiriDays/releases/tag/android-v1.5.1)

**安装提示**　有用户反馈，三星 Android 10（One UI 2.5）上的安装耗时较长，等待后可以完成。请留意系统安装提示。

最低系统版本为 Android 8.0，包名为 `cn.shiridays.app`。界面使用原生 Android 控件，沿用 Windows 版七幅插画、日子分类、公农历和重复规则。应用无需登录，不申请联网权限。

<img src="preview.png" width="320" alt="拾日 Android 版首页，使用示例日子">

## 安装与迁移

1. 在手机上下载 `ShiriDays-1.5.1-Android.apk`，使用文件管理器打开并按系统提示安装。首次打开会生成 5 条可编辑、可删除的示例日子。
2. 在 Windows 版「偏好设置」里导出 `.shiri`，将文件复制到手机。打开拾日的「更多 → 导入日子」，选择文件并核对新增数量。导入按 ID 合并，只增加新记录，已有记录不会被替换。
3. 在「更多」中可导出 `.shiri` 或 JSON，Windows 版也能读取。两者均包含日期、备注和提醒，只有 `.shiri` 保留专属主题、完整照片副本及裁剪位置。备份未加密，请妥善保管。
4. 见面计划、人生进度和偏好设置仅在本机保存，不随日子库迁移。卸载或清除应用数据会丢失应用私有数据。升级请用相同签名覆盖安装，建议提前导出日子。

## 手机操作

- 在「日子」右上角新建或搜索。点图钉置顶，点日子进入详情，可以编辑、删除、设为小组件或导出 PNG 海报。
- 在「月历」点年月可快速跳转，点日期可查看当天日子并新建。编辑日期时也可以直接输入公历日期。支持 1901-02-19 至 2099-12-31，农历按 Windows 版月表计算。
- 在「相逢有期」添加人物，设置年龄、规划年限和频率。详情内的「约下一面」会预填下一个周六及提前一天提醒，保存后成为普通日子。
- 在「更多」查看时光进度、计算日期、开启深色模式或设置统一提醒时间。
- 在「更多 → 时光进度 → 人生进度」填写出生日期和目标年龄，保存后可对照实际进度与体感进度。体感进度取已过天数占总天数比例的平方根，模拟年龄越大、一年过得越快的感受。比如目标是 80 岁，40 岁时实际进度约为 50%，体感进度约为 70.7%。剩余天数仍按日历计算。
- 首次设置提醒时请允许系统通知。默认提醒时间为当地时间上午 9 点，使用系统非精确闹钟，省电策略可能造成延迟。当天过了提醒时间再打开应用会补发。开机、调时和更改时区后会重新安排。被系统强行停止后需手动打开应用。
- 「设为小组件」可把日子或见面计划放到手机桌面。若没有弹出添加提示，长按桌面空白处，从小组件列表中选择拾日。所有实例共用当前选择，点卡片进入详情。Windows 的托盘、置顶透明浮窗、多卡模式、快捷键和 ICO 导出仅限桌面版。

## 在 Windows 构建

使用 JDK 21、Android SDK Platform 35 和 Build Tools 35.0.0。脚本直接调用 aapt2、javac、D8、zipalign 和 apksigner，工具准备好后可离线构建。运行目录为仓库根目录。

```powershell
.\android\build.ps1
```

默认读取 `JAVA_HOME` 与 `ANDROID_HOME`。可传入 `-Jdk`、`-Sdk`、`-PlatformJar` 分别指定 JDK 根目录、SDK 根目录和 android.jar。也可以将这三个路径写入不提交的 `android/local.json`，键名为 `Jdk`、`Sdk`、`PlatformJar`，路径可以使用正斜杠。

构建完成后会自动验证 APK 签名、对齐并输出 SHA-256。默认签名密钥位于 `%USERPROFILE%\.android\shiridays\local.p12`，随机密码由当前 Windows 用户的 DPAPI 保护，保存在同目录的 `local.p12.dpapi`。请保留原签名密钥。换机器时需安全迁移密钥及其密码，单独复制 DPAPI 文件无法保证在新环境解密。也可以通过 `-KeyStore`、`-Alias` 和进程环境变量 `SHIRI_STORE_PASS` 使用自己的签名。

## 验证

以下脚本使用环境变量中的工具路径。日期对照和跨端备份测试还需要 Windows .NET Framework 4.8。后两项只在指定的测试模拟器上执行。把示例序列号换成 `adb devices` 显示的模拟器编号。

```powershell
.\android\test\VerifyDates.ps1
.\android\test\VerifyVisits.ps1
.\android\test\VerifyBackup.ps1 -Serial emulator-5554
.\android\test\VerifyInstall.ps1 -Serial emulator-5554
```

- 日期测试调用原版 C# 生成对照数据，逐日检查农历、节日、节气并核对 8 种重复编码。另检查人生进度的两项百分比、舍入和目标日期边界。
- 见面计划测试包含年、月、周、日四种频率以及闰日、月末和规划到期边界。
- 备份测试执行 Windows → Android → Windows 双向读写并核对照片、裁剪、EXIF 方向与异常文件处理。
- 安装测试会覆盖安装 APK，重启应用并通过界面依次检查日子、月历、相逢有期、更多、时光进度及日期计算。不清空已有数据。
