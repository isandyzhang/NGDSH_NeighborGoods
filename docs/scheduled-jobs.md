# 背景排程

排程由 `NeighborGoods.Api` 內的 `ScheduledJobsWorker` 執行，工作邏輯位於 `NeighborGoods.Workers`。

## 排程清單（UTC）

- `UnreadMessageEmail`：每 1 分鐘
- `LinePreferencePush`：每 5 分鐘
- `UnreadMessageLine`：每 10 分鐘
- `PurchaseRequestExpiration`：每 10 分鐘
- `QuickResponderBadge`：每天 02:00，啟動時若發現錯過上一輪會補跑
- `ListingExpiry`：每小時，預設關閉

## 設定

- `ScheduledJobs__Enabled`：未設定時只在 `Production` 啟用。本機開發若要測試排程，請改連本機資料庫後再設為 `true`。
- `ScheduledJobs__ListingExpiryEnabled`：設為 `true` 才會啟用刊登到期排程。

## 部署限制

Container App 的 `minReplicas` 與 `maxReplicas` 都必須是 `1`。縮到 0 會讓排程停止，多個執行個體則會重複發送通知。

## 從 Azure Functions 切換

1. 在 LINE Developers 將 Webhook URL 改為 `https://api.neighborgoodstw.com/api/v1/integrations/line/webhook`，並按 Verify 確認成功。
2. 停止 `neighborgoods-prod-func-flex`。
3. 執行 Backend CD (Container App) 部署新版 API，確認日誌出現 `Scheduled jobs started`。
4. 觀察一段時間後，刪除 `nbg-sys` 內的 Function App、`neighborgoods-prod-funcflexplan`、`ngfxneighborgoodsprod4h6`、`uai-neighborgoods-prod-funcflex` 與對應的 Application Insights。
