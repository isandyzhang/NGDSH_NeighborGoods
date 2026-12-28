namespace NeighborGoods.Api.Infrastructure.Scheduling;

public sealed class ScheduledJobsOptions
{
    public const string SectionName = "ScheduledJobs";

    /// <summary>
    /// 是否由 API 執行排程。未設定時僅在 Production 啟用，避免本機開發連到正式資料庫時重複發送通知。
    /// </summary>
    public bool? Enabled { get; set; }

    /// <summary>
    /// 刊登到期自動下架與通知。沿用原本停用的狀態，預設關閉。
    /// </summary>
    public bool ListingExpiryEnabled { get; set; }
}
