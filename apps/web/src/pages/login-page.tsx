import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { AxiosError } from 'axios'
import { PenSquare, ShieldCheck } from 'lucide-react'
import { toast } from 'sonner'

import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useAuth } from '@/providers/auth-provider'

export function LoginPage() {
  const navigate = useNavigate()
  const { login } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  const onSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setIsSubmitting(true)

    try {
      await login(email, password)
      navigate('/app', { replace: true })
      toast.success('Cave door open. Welcome back.')
    } catch (error) {
      const message =
        error instanceof AxiosError
          ? (error.response?.data as { detail?: string })?.detail ?? 'Bad login.'
          : 'Bad login.'
      toast.error(message)
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <div className="relative flex min-h-screen items-center justify-center overflow-hidden px-6 py-12">
      <div className="absolute inset-x-0 top-0 h-72 bg-[radial-gradient(circle_at_center,rgba(240,199,122,0.45),transparent_70%)]" />
      <Card className="w-full max-w-5xl overflow-hidden border-border/70 bg-card/90 shadow-2xl backdrop-blur">
        <div className="grid min-h-[620px] md:grid-cols-[1.1fr_0.9fr]">
          <div className="relative flex flex-col justify-between bg-[#1d5f53] px-8 py-10 text-primary-foreground">
            <div className="space-y-6">
              <div className="inline-flex size-14 items-center justify-center rounded-3xl border border-white/15 bg-white/10">
                <PenSquare className="size-7" />
              </div>
              <div className="space-y-3">
                <p className="text-sm uppercase tracking-[0.28em] text-white/75">SabLikh</p>
                <h1 className="max-w-md text-4xl font-extrabold leading-tight tracking-tight">
                  Markdown cave for quick brain fire.
                </h1>
                <p className="max-w-md text-base text-white/78">
                  Write fast. Search fast. Save by itself. No shiny junk.
                </p>
              </div>
            </div>
            <div className="rounded-3xl border border-white/10 bg-white/8 p-5">
              <div className="mb-3 flex items-center gap-3 text-sm font-medium">
                <ShieldCheck className="size-4" />
                Strong cave wall
              </div>
              <p className="text-sm leading-6 text-white/75">
                Short-life access token. Quiet refresh cookie. Soft delete so note not die fast.
              </p>
            </div>
          </div>

          <div className="flex items-center px-6 py-10 md:px-10">
            <div className="mx-auto w-full max-w-md">
              <CardHeader className="px-0">
                <CardTitle className="text-3xl font-bold tracking-tight">Come inside</CardTitle>
                <CardDescription className="text-sm">
                  Put email. Put secret word. Make note.
                </CardDescription>
              </CardHeader>
              <CardContent className="px-0">
                <form className="space-y-5" onSubmit={onSubmit}>
                  <div className="space-y-2">
                    <Label htmlFor="email">Email</Label>
                    <Input
                      id="email"
                      autoComplete="email"
                      placeholder="you@tribe.dev"
                      value={email}
                      onChange={(event) => setEmail(event.target.value)}
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="password">Password</Label>
                    <Input
                      id="password"
                      autoComplete="current-password"
                      placeholder="Big secret word"
                      type="password"
                      value={password}
                      onChange={(event) => setPassword(event.target.value)}
                    />
                  </div>
                  <Button className="h-11 w-full text-sm font-semibold" disabled={isSubmitting} type="submit">
                    {isSubmitting ? 'Cave think...' : 'Enter cave'}
                  </Button>
                </form>
                <p className="mt-5 text-sm text-muted-foreground">
                  No account?{' '}
                  <Link className="font-semibold text-primary hover:underline" to="/register">
                    Make one
                  </Link>
                </p>
              </CardContent>
            </div>
          </div>
        </div>
      </Card>
    </div>
  )
}
