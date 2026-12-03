import { AppRouter } from '@/app/AppRouter'
import { ListingExpiryLoginPrompt } from '@/features/listings/components/ListingExpiryLoginPrompt'
import { ApiWarmupGate } from '@/features/system/components/ApiWarmupGate'
import { AppEntrance } from '@/features/system/components/AppEntrance'

function App() {
  return (
    <ApiWarmupGate>
      <AppEntrance>
        <AppRouter />
        <ListingExpiryLoginPrompt />
      </AppEntrance>
    </ApiWarmupGate>
  )
}

export default App
