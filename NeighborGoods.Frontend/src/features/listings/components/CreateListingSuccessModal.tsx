import { useMemo } from 'react'
import { useNavigate } from 'react-router-dom'
import { ListingLineShareButton } from '@/features/listings/components/ListingLineShareButton'
import type { ShareListingOptions } from '@/features/listings/utils/lineShare'
import { formatListingPrice } from '@/features/listings/utils/listingFormat'
import { AppModal } from '@/shared/ui/modal/AppModal'
import { Button } from '@/shared/ui/Button'

export type CreatedListingSummary = {
  id: string
  title: string
  categoryName: string
  conditionName: string
  isFree: boolean
  price: number
}

type CreateListingSuccessModalProps = {
  open: boolean
  listing: CreatedListingSummary | null
  onClose: () => void
}

export const CreateListingSuccessModal = ({ open, listing, onClose }: CreateListingSuccessModalProps) => {
  const navigate = useNavigate()

  const shareOptions = useMemo((): ShareListingOptions | null => {
    if (!listing) {
      return null
    }
    return {
      listingId: listing.id,
      listingTitle: listing.title,
      priceLabel: formatListingPrice(listing),
      categoryName: listing.categoryName,
      conditionName: listing.conditionName,
    }
  }, [listing])

  const returnTo = listing ? `/listings/${listing.id}` : '/listings'

  const handleNavigate = (path: string) => {
    onClose()
    navigate(path)
  }

  return (
    <AppModal open={open} onClose={onClose} closeLabel="關閉成功視窗" maxWidthClassName="max-w-md">
      <div className="space-y-5 text-center">
        <div className="space-y-3">
          <h2 className="text-2xl font-semibold text-text-main sm:text-3xl">產品新增成功 🎆</h2>
          {listing ? (
            <>
              <p className="text-lg text-text-subtle">
                感謝你的刊登！「{listing.title}」已建立，你可以分享到 LINE，或前往管理商品。
              </p>
              <p className="text-base leading-relaxed text-text-subtle">
                若已在其他地方完成交易，或商品已經售出，請至「我的商品」將狀態更新為「已售出」，謝謝。
              </p>
            </>
          ) : null}
        </div>

        <div className="flex flex-col gap-3">
          <ListingLineShareButton
            options={shareOptions}
            returnTo={returnTo}
            variant="primary"
            compact
            recommendBadge
            flexLabel="分享到交易群組"
            textLabel="分享到交易群組"
            helperText="用你的 LINE 身份發送。請在選單中選擇社宅交易群，讓厝邊一次看到。"
            className="min-h-[3.8rem] text-2xl font-semibold sm:text-3xl"
          />
          <ListingLineShareButton
            options={shareOptions}
            returnTo={returnTo}
            variant="secondary"
            className="min-h-[3.2rem] text-xl font-semibold sm:text-2xl"
          />
          <Button
            type="button"
            variant="secondary"
            fullWidth
            className="min-h-[3.2rem] text-xl font-semibold sm:text-2xl"
            onClick={() => handleNavigate('/my-listings')}
          >
            我的商品
          </Button>
          <Button
            type="button"
            variant="secondary"
            fullWidth
            className="min-h-[3.2rem] text-xl font-semibold sm:text-2xl"
            onClick={() => handleNavigate('/listings')}
          >
            商品列表
          </Button>
        </div>
      </div>
    </AppModal>
  )
}
