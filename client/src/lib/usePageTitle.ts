import { useEffect } from 'react'

/** Sets the browser tab title ("Pick a day and time · Book a chair · Dot & Dapper"); updates when the language changes. */
export function usePageTitle(...parts: (string | undefined)[]) {
  const title = [...parts.filter(Boolean), 'Dot & Dapper'].join(' · ')
  useEffect(() => {
    document.title = title
  }, [title])
}
