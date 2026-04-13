import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { AxiosError } from 'axios'
import { Sparkles, Swords } from 'lucide-react'
import { toast } from 'sonner'

import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useAuth } from '@/providers/auth-provider'

export function RegisterPage() {
  const navigate = useNavigate()
  const { register } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  const onSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setIsSubmitting(true)

    try {
      await register(email, password)
      navigate('/app', { replace: true })
    } catch (error) {
      const message =
        error instanceof AxiosError
          ? (error.response?.data as { detail?: string })?.detail ?? 'Bad signup.'
          : 'Bad signup.'
      toast.error(message)
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <div className="relative flex min-h-screen items-center justify-center overflow-hidden px-6 py-12">
      <div className="absolute inset-0 bg-[radial-gradient(circle_at_top_right,rgba(26,107,91,0.16),transparent_38%),radial-gradient(circle_at_bottom_left,rgba(240,199,122,0.28),transparent_35%)]" />
      <Card className="w-full max-w-5xl overflow-hidden border-border/70 bg-card/90 shadow-2xl backdrop-blur">
        <div className="grid min-h-[620px] md:grid-cols-[0.92fr_1.08fr]">
          <div className="flex items-center px-6 py-10 md:px-10">
            <div className="mx-auto w-full max-w-md">
              <CardHeader className="px-0">
                <CardTitle className="text-3xl font-bold tracking-tight">Make new cave</CardTitle>
                <CardDescription className="text-sm">
                  One email. One strong secret. Then write all things.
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
                      autoComplete="new-password"
                      placeholder="At least 8, with one number"
                      type="password"
                      value={password}
                      onChange={(event) => setPassword(event.target.value)}
                    />
                  </div>
                  <Button className="h-11 w-full text-sm font-semibold" disabled={isSubmitting} type="submit">
                    {isSubmitting ? 'Cave make...' : 'Make cave'}
                  </Button>
                </form>
                <p className="mt-5 text-sm text-muted-foreground">
                  Already have cave?{' '}
                  <Link className="font-semibold text-primary hover:underline" to="/login">
                    Enter here
                  </Link>
                </p>
              </CardContent>
            </div>
          </div>

          <div className="relative flex flex-col justify-between bg-[#f0c77a] px-8 py-10 text-[#3c2a08]">
            <div className="space-y-6">
              <div className="inline-flex size-14 items-center justify-center rounded-3xl border border-black/10 bg-white/35">
                <Sparkles className="size-7" />
              </div>
              <div className="space-y-3">
                <p className="text-sm uppercase tracking-[0.28em] text-[#6c4c0f]/75">First fire</p>
                <h1 className="max-w-md text-4xl font-extrabold leading-tight tracking-tight">
                  Small tool. Sharp teeth. Big memory.
                </h1>
                <p className="max-w-md text-base text-[#5a4418]">
                  Markdown editor, tags, search, autosave. Simple like rock axe. Strong like rock axe.
                </p>
              </div>
            </div>
            <div className="rounded-3xl border border-black/10 bg-white/35 p-5">
              <div className="mb-3 flex items-center gap-3 text-sm font-medium">
                <Swords className="size-4" />
                Cave rule
              </div>
              <p className="text-sm leading-6 text-[#5a4418]">
                Password need eight marks and one number mark. Weak secret make mammoth laugh.
              </p>
            </div>
          </div>
        </div>
      </Card>
    </div>
  )
}
