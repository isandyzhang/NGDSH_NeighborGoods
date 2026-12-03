export type ListingTone = 'free' | 'charity' | 'trade'

/** 篩選、搜尋、下拉選項的選中態。`!` 用來蓋過 Button secondary 的底色。 */
export const filterSelectedClass =
  '!border-filter-border !bg-filter !text-text-main shadow-filter hover:!bg-filter-strong'

export const filterSelectedMenuClass = 'bg-filter font-semibold text-text-main'

export const filterIdleClass = 'border-border bg-surface text-text-main hover:bg-surface-2'

/** 首頁快速篩選：邊框與填色同一色。 */
export const quickToneActiveClass: Record<ListingTone, string> = {
  free: '!border-free !bg-free !text-white hover:!bg-free-strong',
  charity: '!border-charity !bg-charity !text-white hover:!bg-charity-strong',
  trade: '!border-trade !bg-trade !text-white hover:!bg-trade-strong',
}

/** 刊登表單切換鈕使用透明邊框，避免跟外框疊成雙線。 */
export const formToneActiveClass: Record<ListingTone, string> = {
  free: '!border-transparent !bg-free !text-white hover:!bg-free-strong',
  charity: '!border-transparent !bg-charity !text-white hover:!bg-charity-strong',
  trade: '!border-transparent !bg-trade !text-white hover:!bg-trade-strong',
}

const formToggleLayout = 'min-h-[3.2rem] rounded-xl border px-4 py-2 text-[1.45rem] font-semibold transition'
const formToggleIdle = 'border-border bg-surface text-[#4f463f] hover:bg-surface-2'

export const listingToggleClass = (tone: ListingTone, active: boolean) =>
  `${formToggleLayout} ${active ? formToneActiveClass[tone] : formToggleIdle}`
