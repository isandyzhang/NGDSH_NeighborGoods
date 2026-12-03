import { AnimatePresence, motion } from 'framer-motion'
import { useEffect, useState, type PropsWithChildren } from 'react'

const ENTRANCE_HOLD_MS = 1_200
const ENTRANCE_FADE_MS = 0.45
const ENTRANCE_EASE = [0.22, 1, 0.36, 1] as const

const prefersReducedMotion = (): boolean => {
  if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
    return false
  }
  return window.matchMedia('(prefers-reduced-motion: reduce)').matches
}

export const AppEntrance = ({ children }: PropsWithChildren) => {
  const [visible, setVisible] = useState(() => !prefersReducedMotion())

  useEffect(() => {
    if (!visible) {
      return
    }

    const timer = window.setTimeout(() => {
      setVisible(false)
    }, ENTRANCE_HOLD_MS)

    return () => {
      window.clearTimeout(timer)
    }
  }, [visible])

  return (
    <>
      {children}
      <AnimatePresence>
        {visible ? (
          <motion.div
            key="app-entrance"
            className="fixed inset-0 z-[100] flex items-center justify-center bg-bg px-4"
            initial={{ opacity: 1 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            transition={{ duration: ENTRANCE_FADE_MS, ease: ENTRANCE_EASE }}
            style={{ pointerEvents: 'none' }}
            aria-hidden="true"
          >
            <div className="text-center">
              <p className="animate-fade-in text-sm uppercase tracking-[0.18em] text-text-subtle">
                NeighborGoods
              </p>
              <h1
                className="animate-fade-in mt-3 text-4xl font-semibold leading-tight text-text-main sm:text-5xl"
                style={{ animationDelay: '120ms' }}
              >
                社宅<span className="marker-wipe">專屬</span>
              </h1>
            </div>
          </motion.div>
        ) : null}
      </AnimatePresence>
    </>
  )
}
