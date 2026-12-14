# BabyTime 简体中文指南

BabyTime 是可在自己的服务器上运行的家庭面板。两位家长可共享喂奶记录、生长测量、待办事项、采购清单、照片、文件和聊天消息。每个账户可单独设置登录后的首页和主题色。

在登录页或顶部导航的语言菜单中选择 **简体中文**。截图使用虚构家庭的数据，界面为英语。

![包含宝宝档案、家庭备忘录和待办事项的首页](../screenshots/dashboard.png)

## 喂养

进入 **喂养**，选择宝宝，再点按 **开始左侧喂奶** 或 **开始右侧喂奶**。喂奶中可换到另一侧，暂停后点按任意一侧继续。点按 **结束** 后，两侧的时长会保存在同一条记录里。刷新页面时，服务器上已保存的计时记录可以恢复。对于支持的浏览器，只要计时正在运行且标签页可见，屏幕就会保持唤醒。

结束后可以分别记录吐奶、湿尿布和大便。每个选项都会单独保存。选择 **稍后填写** 可以关闭提示，之后从上次喂奶重新打开观察项。如果要补记以前的喂奶，请选择 **添加记录**。支持单侧或双侧。如果选择双侧，请注明最后喂哪一侧。时长不确定时可留空，也可以只记录观察情况或填写备注。

**下次喂奶** 根据上次喂奶的开始时间，分别显示 3、3.5、4、4.5 和 5 小时后的时间。切换 **日**、**周** 和 **月** 来查看历史，或按日期、侧别和吐奶情况筛选。备注也可以搜索。

![喂奶计时、下次喂奶时间及历史图表](../screenshots/feeding.png)

![喂奶后关于吐奶、尿液和大便的记录选项](feeding-observations.png)

## 吸奶

进入 **吸奶**，选择宝宝，并填写吸奶的日期和时间。分别填写左右两侧的毫升数，也可以添加备注。没有记录的一侧可留空，测得为零时填写 `0`。可按日期查找记录和总量，编辑或删除已有记录，也可以将选定时段导出为 PDF。也可以记录吸奶时长（分钟）。

![带有左右奶量和备注的吸奶记录](../screenshots/pumping.png)

## 体重、身长和体温

每种测量都有独立的页面、图表、历史和 PDF 导出。体重以克为单位，身长以厘米为单位，体温以摄氏度为单位。选择宝宝并填写测量时间和值。使用 7 天、30 天、90 天、**全部日期**或自定义日期范围，可以同步更新图表和历史记录。保存后仍可编辑或删除测量。体温图使用颜色标记不同区间，并在图表下方提供参考链接。

![带有日期范围、趋势图和录入表单的体重页面](../screenshots/weight.png)

[身长](../screenshots/length.png) · [体温](../screenshots/temperature.png)

## 家庭协作

- **宝宝档案和首页。** 可登记姓名、出生日期、妊娠开始日期和预产期。根据已有日期，首页会显示宝宝年龄或孕期进度，以及共享备忘录和即将到期的事项。[宝宝档案](../screenshots/baby-profiles.png)
- **待办清单。** 添加截止日期、优先级、照片或链接，将任务分配给另一位家长，并按状态、类别或负责人筛选。[待办清单](../screenshots/checklist.png)
- **采购。** 保存数量、预计单价和商品链接。标记已采购的项目，查看预计总额和待采购金额。[采购](../screenshots/purchases.png)
- **照片、文件和聊天。** 上传相册照片并添加说明，共享可下载的文件，向另一位家长发送消息。[照片](../screenshots/photos.png) · [文件](../screenshots/files.png) · [聊天](../screenshots/chat.png)
- **PDF。** 从各页面导出单个部分，或从首页下载完整档案。测量导出使用当前选择的宝宝和日期范围。喂养导出包含各宝宝档案中保存的喂奶历史。打开 PDF 中链接的原始文件需要登录。

## Android 和账户设置

应用需要 Android 11 或更高版本以及互联网连接。通过浏览器登录时，应用会打开默认浏览器。如果浏览器中已有 BabyTime 会话，可直接批准设备并选择 **打开 BabyTime**。也可以在应用中直接登录。通过 **设置 → 设备管理** 查看受信任的设备并撤销它们的访问权限。

在 Android 应用的 **喂养 → 喂奶通知** 中选择宝宝，然后开启通知。如果 Android 提示，请授权发送通知。点按常驻通知即可返回喂养页面。PDF 保存在下载目录中。Android 13 或更高版本支持在系统设置中为应用选择语言。家庭面板的语言通过 BabyTime 的语言菜单设置。

在 **设置** 中可更改登录后打开的页面及主题色。默认首页是喂养页面。连接中断时，可在恢复连接对话框中选择 **立即刷新**，重新加载当前页面。[设置页面](../screenshots/settings.png) · [移动浏览器中的计时器](../screenshots/feeding-mobile.png)

## 安装和测试

安装 .NET 10 SDK 和 PostgreSQL。创建空数据库和有权创建及修改表的数据库角色。复制示例配置，填写 PostgreSQL 连接字符串和两个家长账户。请使用不同的电子邮件地址。密码至少 12 个字符，包含大小写字母、数字和特殊字符。如需以简体中文创建初始待办事项，请将 `SeedCulture` 设置为 `zh-CN`。之前保存内容的文字保持原样。

```bash
cp BabyTime.Web/appsettings.example.json BabyTime.Web/appsettings.json
dotnet run --project BabyTime.Web --launch-profile http
```

首次启动后，请运行以下采购和照片数据库迁移脚本。

```bash
psql -h localhost -U babytime -d babytime -v ON_ERROR_STOP=1 \
  -f BabyTime.Web/Migrations/Scripts/20260523000000_AddPurchasesAndBabyPhotos.sql
```

打开[本地登录页](http://localhost:5044/inloggen)。多人使用时，请使用 HTTPS。将凭证存放在环境变量或 Git 忽略的本地配置文件中。备份数据库、上传文件及数据保护密钥，并通过 `DataProtection:KeyPath` 设置持久化目录。

```bash
dotnet test BabyTime.Tests/BabyTime.Tests.csproj
```

若要执行 PostgreSQL 集成测试，请将 `BABYTIME_TEST_POSTGRES` 设置为专用测试服务器的连接字符串。测试角色需要有权连接到 `postgres` 并创建数据库。测试会创建和删除自己的临时数据库。

## 构建 Android 应用

需要 Bash、JDK 17、Android SDK Platform 36、D8/R8，以及 `aapt2`、`zipalign`、`apksigner` 和 `zip`。设置 `JAVA_HOME`、`ANDROID_JAR` 和 `R8_JAR`。也可在 `AAPT2` 和 `ZIPALIGN` 中指定工具路径。若要使用自己的 HTTPS 服务器，请在构建前修改 `MainActivity.java`、`BrowserSignIn.java` 和 `FeedingNotification.java` 中的服务器地址。

```bash
bash BabyTime.Android/build.sh
apksigner sign --ks /path/to/your-keystore.jks \
  --out BabyTime.Android/build/BabyTime.apk \
  BabyTime.Android/build/BabyTime-unsigned.apk
apksigner verify BabyTime.Android/build/BabyTime.apk
```

使用自己的密钥为 APK 签名。若要在原安装上更新 `com.infamust.babytime`，请选择相同签名密钥，并提高清单中的 `versionCode`。

## 参与贡献与许可证

报告问题时，请说明应用版本、平台和复现步骤。提交修改时，请派生仓库，从 `main` 创建分支，完成一项具体修改并运行测试，然后打开拉取请求。说明改动和验证方式。涉及界面时，可附上使用虚构数据的截图。

可用 AI 协助编写代码、测试、翻译和文档。请审核并验证输出、遵守相关许可证，并避免在 AI 请求或贡献中包含凭证和私人家庭数据。BabyTime 源代码遵循 [MIT 许可证](../../LICENSE)。随附组件和中文 PDF 字体保留各自的许可证。

[完整截图集](../screenshots/README.md) · [简体中文宣传册](BabyTime-overview.pdf)
