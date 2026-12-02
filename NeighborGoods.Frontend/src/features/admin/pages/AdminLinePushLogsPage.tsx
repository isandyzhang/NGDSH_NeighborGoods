import { useCallback, useEffect, useState } from 'react'
import {
  adminApi,
  type AdminLinePushLogItem,
  type AdminLinePushLogList,
} from '@/features/admin/api/adminApi'
import { ApiClientError } from '@/shared/types/api'
import { Button } from '@/shared/ui/Button'
import { AppModal } from '@/shared/ui/modal/AppModal'
import { ErrorState } from '@/shared/ui/state/ErrorState'
import { PageSkeleton } from '@/shared/ui/state/PageSkeleton'

const KIND_OPTIONS = [
  { value: '', label: '全部來源' },
  { value: 'Unread', label: 'Unread' },
  { value: 'Preference', label: 'Preference' },
  { value: 'PurchaseReminder', label: 'PurchaseReminder' },
  { value: 'ListingExpiry', label: 'ListingExpiry' },
  { value: 'Binding', label: 'Binding' },
  { value: 'AdminTest', label: 'AdminTest' },
  { value: 'TransactionGroup', label: 'TransactionGroup' },
] as const

const SUCCESS_OPTIONS = [
  { value: '', label: '全部結果' },
  { value: 'true', label: '成功' },
  { value: 'false', label: '失敗' },
] as const

const toLocalDate = (value: string) => {
  const trimmed = value.trim()
  const normalized = /(?:Z|[+-]\d{2}:\d{2})$/i.test(trimmed) ? trimmed : `${trimmed}Z`
  return new Date(normalized)
}

const formatDateTime = (value: string) =>
  toLocalDate(value).toLocaleString('zh-TW', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  })

const maskLineUserId = (value: string) => {
  if (!value) {
    return '-'
  }
  if (value.length <= 8) {
    return value
  }
  return `…${value.slice(-8)}`
}

const toDateInputValue = (date: Date) => {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

const defaultFromDate = () => {
  const date = new Date()
  date.setDate(date.getDate() - 7)
  return toDateInputValue(date)
}

export const AdminLinePushLogsPage = () => {
  const [data, setData] = useState<AdminLinePushLogList | null>(null)
  const [page, setPage] = useState(1)
  const [totalPages, setTotalPages] = useState(1)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<AdminLinePushLogItem | null>(null)
  const [kind, setKind] = useState('')
  const [success, setSuccess] = useState('')
  const [fromDate, setFromDate] = useState(defaultFromDate)
  const [toDate, setToDate] = useState('')

  const loadLogs = useCallback(
    async (targetPage: number) => {
      setLoading(true)
      setError(null)
      try {
        const result = await adminApi.listLinePushLogs({
          page: targetPage,
          pageSize: 20,
          kind: kind || undefined,
          success: success === '' ? undefined : success === 'true',
          from: fromDate ? new Date(`${fromDate}T00:00:00`).toISOString() : undefined,
          to: toDate ? new Date(`${toDate}T23:59:59`).toISOString() : undefined,
        })
        setData(result)
        setPage(result.page)
        setTotalPages(Math.max(result.totalPages, 1))
      } catch (err) {
        setError(err instanceof ApiClientError ? err.message : '讀取 LINE push 紀錄失敗')
      } finally {
        setLoading(false)
      }
    },
    [fromDate, kind, success, toDate],
  )

  useEffect(() => {
    void loadLogs(page)
  }, [loadLogs, page])

  if (loading && !data) {
    return <PageSkeleton className="h-96" />
  }

  if (error && !data) {
    return <ErrorState description={error} onRetry={() => void loadLogs(page)} />
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-semibold text-text-main">LINE Push 紀錄</h1>
        <Button type="button" variant="secondary" disabled={loading} onClick={() => void loadLogs(page)}>
          重新整理
        </Button>
      </div>

      <div className="flex flex-wrap items-end gap-3 rounded-xl border border-border bg-surface p-4">
        <label className="space-y-1 text-sm text-text-subtle">
          <span>來源</span>
          <select
            className="block rounded-lg border border-border bg-surface-2 px-3 py-2 text-text-main"
            value={kind}
            onChange={(event) => {
              setPage(1)
              setKind(event.target.value)
            }}
          >
            {KIND_OPTIONS.map((option) => (
              <option key={option.value || 'all'} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </label>

        <label className="space-y-1 text-sm text-text-subtle">
          <span>結果</span>
          <select
            className="block rounded-lg border border-border bg-surface-2 px-3 py-2 text-text-main"
            value={success}
            onChange={(event) => {
              setPage(1)
              setSuccess(event.target.value)
            }}
          >
            {SUCCESS_OPTIONS.map((option) => (
              <option key={option.value || 'all'} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </label>

        <label className="space-y-1 text-sm text-text-subtle">
          <span>起日</span>
          <input
            type="date"
            className="block rounded-lg border border-border bg-surface-2 px-3 py-2 text-text-main"
            value={fromDate}
            onChange={(event) => {
              setPage(1)
              setFromDate(event.target.value)
            }}
          />
        </label>

        <label className="space-y-1 text-sm text-text-subtle">
          <span>迄日</span>
          <input
            type="date"
            className="block rounded-lg border border-border bg-surface-2 px-3 py-2 text-text-main"
            value={toDate}
            onChange={(event) => {
              setPage(1)
              setToDate(event.target.value)
            }}
          />
        </label>
      </div>

      {data ? (
        <p className="text-sm text-text-subtle">
          篩選範圍共 {data.totalCount} 筆，成功 {data.successCount} 筆（會計入 LINE 配額）
        </p>
      ) : null}

      {error ? <p className="text-sm text-rose-600">{error}</p> : null}

      <div className="overflow-x-auto rounded-xl border border-border bg-surface">
        <table className="min-w-full text-left text-sm">
          <thead className="border-b border-border bg-surface-2 text-text-subtle">
            <tr>
              <th className="px-4 py-3 font-medium">時間</th>
              <th className="px-4 py-3 font-medium">來源</th>
              <th className="px-4 py-3 font-medium">使用者</th>
              <th className="px-4 py-3 font-medium">LINE ID</th>
              <th className="px-4 py-3 font-medium">結果</th>
              <th className="px-4 py-3 font-medium">AltText</th>
              <th className="px-4 py-3 font-medium" />
            </tr>
          </thead>
          <tbody>
            {data?.items.length ? (
              data.items.map((item) => (
                <tr key={item.id} className="border-b border-border last:border-b-0">
                  <td className="whitespace-nowrap px-4 py-3 text-text-main">{formatDateTime(item.createdAt)}</td>
                  <td className="whitespace-nowrap px-4 py-3 text-text-subtle">{item.kind}</td>
                  <td className="whitespace-nowrap px-4 py-3 text-text-subtle">
                    {item.displayName ?? item.userId ?? '-'}
                  </td>
                  <td className="whitespace-nowrap px-4 py-3 text-text-subtle">{maskLineUserId(item.lineUserId)}</td>
                  <td className="whitespace-nowrap px-4 py-3">
                    <span className={item.success ? 'text-emerald-700' : 'text-rose-600'}>
                      {item.success ? '成功' : item.resultCode}
                    </span>
                  </td>
                  <td className="max-w-xs truncate px-4 py-3 text-text-subtle">{item.altText || '-'}</td>
                  <td className="whitespace-nowrap px-4 py-3 text-right">
                    <button type="button" className="underline" onClick={() => setSelected(item)}>
                      查看
                    </button>
                  </td>
                </tr>
              ))
            ) : (
              <tr>
                <td colSpan={7} className="px-4 py-8 text-center text-text-muted">
                  尚無 LINE push 紀錄
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {totalPages > 1 ? (
        <div className="flex items-center gap-3">
          <Button type="button" variant="secondary" disabled={page <= 1 || loading} onClick={() => setPage((p) => p - 1)}>
            上一頁
          </Button>
          <span className="text-sm text-text-subtle">
            第 {page} / {totalPages} 頁
          </span>
          <Button
            type="button"
            variant="secondary"
            disabled={page >= totalPages || loading}
            onClick={() => setPage((p) => p + 1)}
          >
            下一頁
          </Button>
        </div>
      ) : null}

      <AppModal open={Boolean(selected)} onClose={() => setSelected(null)} maxWidthClassName="max-w-2xl">
        {selected ? (
          <div className="space-y-3 text-sm text-text-subtle">
            <p className="text-lg font-semibold text-text-main">Push 詳情</p>
            <p>時間：{formatDateTime(selected.createdAt)}</p>
            <p>來源：{selected.kind}</p>
            <p>使用者：{selected.displayName ?? '-'}（{selected.userId ?? '-'}）</p>
            <p>LINE UserId：{selected.lineUserId || '-'}</p>
            <p>
              結果：{selected.success ? '成功' : '失敗'}（{selected.resultCode}）
            </p>
            <p>HTTP：{selected.httpStatusCode ?? '-'}</p>
            <p>AltText：{selected.altText || '-'}</p>
            <p>ConversationId：{selected.conversationId ?? '-'}</p>
            <p>ListingId：{selected.listingId ?? '-'}</p>
            <p>RelatedEntityId：{selected.relatedEntityId ?? '-'}</p>
            <p className="whitespace-pre-wrap">ProviderResponse：{selected.providerResponse ?? '-'}</p>
          </div>
        ) : null}
      </AppModal>
    </div>
  )
}
