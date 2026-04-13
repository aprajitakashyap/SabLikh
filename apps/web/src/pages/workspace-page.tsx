import { startTransition, useDeferredValue, useEffect, useMemo, useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AxiosError } from 'axios'
import CodeMirror from '@uiw/react-codemirror'
import { markdown } from '@codemirror/lang-markdown'
import { oneDark } from '@codemirror/theme-one-dark'
import { LogOut, Menu, Plus, Search, Tag as TagIcon, Trash2 } from 'lucide-react'
import Markdown from 'react-markdown'
import rehypeHighlight from 'rehype-highlight'
import remarkGfm from 'remark-gfm'
import { toast } from 'sonner'

import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { ScrollArea } from '@/components/ui/scroll-area'
import { Separator } from '@/components/ui/separator'
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from '@/components/ui/sheet'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { useDebouncedValue } from '@/hooks/use-debounced-value'
import { apiClient } from '@/lib/http'
import type {
  NoteDetail,
  NoteSummary,
  NoteWriteResponse,
  PagedResult,
  Tag,
} from '@/lib/types'
import { useAuth } from '@/providers/auth-provider'
import { useUiStore } from '@/store/ui-store'

type DraftNote = {
  id: string | null
  title: string
  content: string
  tags: string[]
  updatedAt: string | null
}

type SaveStatus = 'idle' | 'saving' | 'saved' | 'error'

const emptyDraft: DraftNote = {
  id: null,
  title: '',
  content: '',
  tags: [],
  updatedAt: null,
}

function getErrorMessage(error: unknown, fallback: string) {
  if (error instanceof AxiosError) {
    return (error.response?.data as { detail?: string })?.detail ?? fallback
  }

  return fallback
}

export function WorkspacePage() {
  const queryClient = useQueryClient()
  const { user, logout } = useAuth()
  const activeNoteId = useUiStore((state) => state.activeNoteId)
  const setActiveNoteId = useUiStore((state) => state.setActiveNoteId)
  const sidebarOpen = useUiStore((state) => state.sidebarOpen)
  const setSidebarOpen = useUiStore((state) => state.setSidebarOpen)

  const [search, setSearch] = useState('')
  const deferredSearch = useDeferredValue(search)
  const debouncedSearch = useDebouncedValue(deferredSearch, 350)
  const [selectedTags, setSelectedTags] = useState<string[]>([])
  const [draft, setDraft] = useState<DraftNote>(emptyDraft)
  const [saveStatus, setSaveStatus] = useState<SaveStatus>('idle')
  const [isTagDialogOpen, setIsTagDialogOpen] = useState(false)
  const [newTagName, setNewTagName] = useState('')

  const lastSavedFingerprint = useRef('')

  const tagsQuery = useQuery({
    queryKey: ['tags'],
    queryFn: async () => {
      const response = await apiClient.get<Tag[]>('/api/v1/tags')
      return response.data
    },
  })

  const notesQuery = useQuery({
    queryKey: ['notes', debouncedSearch, selectedTags],
    placeholderData: (previous) => previous,
    queryFn: async () => {
      const response = await apiClient.get<PagedResult<NoteSummary>>('/api/v1/notes', {
        params: {
          q: debouncedSearch || undefined,
          tags: selectedTags.length > 0 ? selectedTags.join(',') : undefined,
        },
      })
      return response.data
    },
  })

  const noteQuery = useQuery({
    queryKey: ['note', activeNoteId],
    enabled: Boolean(activeNoteId),
    queryFn: async () => {
      const response = await apiClient.get<NoteDetail>(`/api/v1/notes/${activeNoteId}`)
      return response.data
    },
  })

  useEffect(() => {
    const firstNoteId = notesQuery.data?.items[0]?.id
    if (!activeNoteId && firstNoteId && draft.id === null && !draft.title && !draft.content) {
      startTransition(() => setActiveNoteId(firstNoteId))
    }
  }, [activeNoteId, draft.content, draft.id, draft.title, notesQuery.data?.items, setActiveNoteId])

  useEffect(() => {
    if (!noteQuery.data) {
      return
    }

    const nextDraft: DraftNote = {
      id: noteQuery.data.id,
      title: noteQuery.data.title,
      content: noteQuery.data.content,
      tags: noteQuery.data.tags,
      updatedAt: noteQuery.data.updatedAt,
    }

    setDraft(nextDraft)
    lastSavedFingerprint.current = JSON.stringify(nextDraft)
  }, [noteQuery.data])

  const createNoteMutation = useMutation({
    mutationFn: async (payload: { title: string; content: string }) => {
      const response = await apiClient.post<NoteWriteResponse>('/api/v1/notes', payload)
      return response.data
    },
    onSuccess: async (response, variables) => {
      const nextDraft: DraftNote = {
        id: response.id,
        title: response.title,
        content: variables.content,
        tags: [],
        updatedAt: response.updatedAt,
      }
      setDraft(nextDraft)
      setActiveNoteId(response.id)
      lastSavedFingerprint.current = JSON.stringify(nextDraft)
      setSaveStatus('saved')
      await queryClient.invalidateQueries({ queryKey: ['notes'] })
      await queryClient.invalidateQueries({ queryKey: ['note', response.id] })
    },
    onError: (error) => {
      setSaveStatus('error')
      toast.error(getErrorMessage(error, 'Cave fail to make note.'))
    },
  })

  const updateNoteMutation = useMutation({
    mutationFn: async (payload: { id: string; title: string; content: string }) => {
      const response = await apiClient.put<NoteWriteResponse>(`/api/v1/notes/${payload.id}`, {
        title: payload.title,
        content: payload.content,
      })
      return response.data
    },
    onSuccess: async (response, variables) => {
      const nextDraft = {
        ...draft,
        id: response.id,
        title: response.title,
        content: variables.content,
        updatedAt: response.updatedAt,
      }
      setDraft(nextDraft)
      lastSavedFingerprint.current = JSON.stringify(nextDraft)
      setSaveStatus('saved')
      await queryClient.invalidateQueries({ queryKey: ['notes'] })
      await queryClient.invalidateQueries({ queryKey: ['note', response.id] })
    },
    onError: (error) => {
      setSaveStatus('error')
      toast.error(getErrorMessage(error, 'Cave fail to save note.'))
    },
  })

  const deleteNoteMutation = useMutation({
    mutationFn: async (noteId: string) => {
      await apiClient.delete(`/api/v1/notes/${noteId}`)
    },
    onSuccess: async () => {
      setDraft(emptyDraft)
      setActiveNoteId(null)
      setSaveStatus('idle')
      await queryClient.invalidateQueries({ queryKey: ['notes'] })
      toast.success('Note go sleep in soft-delete cave.')
    },
  })

  const createTagMutation = useMutation({
    mutationFn: async (name: string) => {
      const response = await apiClient.post<Tag>('/api/v1/tags', { name })
      return response.data
    },
    onSuccess: async () => {
      setNewTagName('')
      setIsTagDialogOpen(false)
      await queryClient.invalidateQueries({ queryKey: ['tags'] })
      toast.success('New tag club made.')
    },
    onError: (error) => toast.error(getErrorMessage(error, 'Tag no good.')),
  })

  const toggleTagMutation = useMutation({
    mutationFn: async ({ tagId, attached }: { tagId: string; attached: boolean }) => {
      if (!draft.id) {
        throw new Error('No active note.')
      }

      if (attached) {
        await apiClient.delete(`/api/v1/notes/${draft.id}/tags/${tagId}`)
      } else {
        await apiClient.post(`/api/v1/notes/${draft.id}/tags/${tagId}`)
      }
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['note', draft.id] })
      await queryClient.invalidateQueries({ queryKey: ['notes'] })
      await queryClient.invalidateQueries({ queryKey: ['tags'] })
    },
    onError: (error) => toast.error(getErrorMessage(error, 'Tag move fail.')),
  })

  useEffect(() => {
    const fingerprint = JSON.stringify(draft)
    if (fingerprint === lastSavedFingerprint.current) {
      return
    }

    const hasContent = Boolean(draft.title.trim() || draft.content.trim())
    if (!hasContent) {
      setSaveStatus('idle')
      return
    }

    if (!draft.id) {
      setSaveStatus('saving')
      createNoteMutation.mutate({
        title: draft.title,
        content: draft.content,
      })
      return
    }

    setSaveStatus('saving')
    const timeout = window.setTimeout(() => {
      updateNoteMutation.mutate({
        id: draft.id!,
        title: draft.title,
        content: draft.content,
      })
    }, 2000)

    return () => window.clearTimeout(timeout)
  }, [createNoteMutation, draft, updateNoteMutation])

  const availableTags = tagsQuery.data ?? []
  const activeNoteLabel = draft.title.trim() || 'Untitled'
  const saveLabel =
    saveStatus === 'saving'
      ? 'Saving...'
      : saveStatus === 'saved'
        ? 'Saved'
        : saveStatus === 'error'
          ? 'Save failed'
          : 'Idle'

  const selectedTagSet = useMemo(() => new Set(selectedTags), [selectedTags])
  const noteTagSet = useMemo(() => new Set(draft.tags), [draft.tags])

  const sidebar = (
    <div className="flex h-full flex-col">
      <div className="space-y-4 p-4">
        <div className="flex items-center justify-between gap-3">
          <div>
            <p className="text-xs font-semibold uppercase tracking-[0.28em] text-muted-foreground">
              SabLikh
            </p>
            <h2 className="mt-1 text-xl font-bold tracking-tight">Note cave</h2>
          </div>
          <Button
            className="rounded-2xl"
            onClick={() => {
              setActiveNoteId(null)
              setDraft(emptyDraft)
              setSaveStatus('idle')
            }}
            size="sm"
          >
            <Plus className="size-4" />
            New
          </Button>
        </div>

        <div className="relative">
          <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            className="h-11 rounded-2xl pl-9"
            placeholder="Find by title or words..."
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
        </div>

        <div className="space-y-3">
          <div className="flex items-center justify-between">
            <p className="text-xs font-semibold uppercase tracking-[0.2em] text-muted-foreground">
              Tag filter
            </p>
            <Button onClick={() => setIsTagDialogOpen(true)} size="sm" variant="ghost">
              <TagIcon className="size-4" />
              Add
            </Button>
          </div>
          <div className="flex flex-wrap gap-2">
            {availableTags.length === 0 ? (
              <p className="text-sm text-muted-foreground">No tag yet.</p>
            ) : (
              availableTags.map((tag) => (
                <button
                  key={tag.id}
                  className={`rounded-full border px-3 py-1.5 text-xs font-medium transition ${
                    selectedTagSet.has(tag.name)
                      ? 'border-primary bg-primary text-primary-foreground'
                      : 'border-border bg-background/70 text-foreground hover:bg-secondary'
                  }`}
                  onClick={() =>
                    setSelectedTags((current) =>
                      current.includes(tag.name)
                        ? current.filter((value) => value !== tag.name)
                        : [...current, tag.name],
                    )
                  }
                  type="button"
                >
                  {tag.name}
                </button>
              ))
            )}
          </div>
        </div>
      </div>

      <Separator />

      <ScrollArea className="min-h-0 flex-1">
        <div className="space-y-2 p-4">
          {notesQuery.data?.items.length ? (
            notesQuery.data.items.map((note) => (
              <button
                key={note.id}
                className={`w-full rounded-3xl border p-4 text-left transition ${
                  draft.id === note.id
                    ? 'border-primary/60 bg-primary/8 shadow-sm'
                    : 'border-border/70 bg-card/70 hover:bg-secondary/70'
                }`}
                onClick={() => {
                  startTransition(() => setActiveNoteId(note.id))
                  setSidebarOpen(false)
                }}
                type="button"
              >
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <h3 className="truncate text-sm font-semibold text-foreground">{note.title}</h3>
                    <p className="mt-1 line-clamp-2 text-xs leading-5 text-muted-foreground">
                      {note.excerpt || 'Fresh stone. No words yet.'}
                    </p>
                  </div>
                  <span className="shrink-0 text-[11px] text-muted-foreground">
                    {new Date(note.updatedAt).toLocaleDateString()}
                  </span>
                </div>
                <div className="mt-3 flex flex-wrap gap-2">
                  {note.tags.map((tag) => (
                    <Badge key={`${note.id}-${tag}`} variant="outline">
                      {tag}
                    </Badge>
                  ))}
                </div>
              </button>
            ))
          ) : (
            <Card className="border-dashed bg-card/70">
              <CardContent className="space-y-3 p-6 text-center">
                <p className="text-sm font-medium">No note here.</p>
                <p className="text-sm text-muted-foreground">Hit new. Hit keyboard. Make spark.</p>
              </CardContent>
            </Card>
          )}
        </div>
      </ScrollArea>
    </div>
  )

  return (
    <div className="min-h-screen px-4 py-4 md:px-6">
      <div className="mx-auto flex min-h-[calc(100vh-2rem)] max-w-[1600px] overflow-hidden rounded-[2rem] border border-border/70 bg-card/70 shadow-[0_25px_80px_rgba(49,33,11,0.12)] backdrop-blur-xl">
        <aside className="hidden w-[340px] shrink-0 border-r border-border/70 bg-sidebar md:block">
          {sidebar}
        </aside>

        <div className="flex min-w-0 flex-1 flex-col">
          <header className="flex items-center justify-between border-b border-border/70 px-4 py-3 md:px-6">
            <div className="flex items-center gap-3">
              <Button className="md:hidden" onClick={() => setSidebarOpen(true)} size="icon-sm" variant="outline">
                <Menu className="size-4" />
              </Button>
              <div>
                <p className="text-xs uppercase tracking-[0.22em] text-muted-foreground">Live note</p>
                <h1 className="text-lg font-bold tracking-tight">{activeNoteLabel}</h1>
              </div>
            </div>

            <div className="flex items-center gap-2">
              <Badge
                className="rounded-full px-3 py-1 text-xs"
                variant={saveStatus === 'error' ? 'destructive' : 'secondary'}
              >
                {saveLabel}
              </Badge>
              <Button onClick={() => void logout()} size="sm" variant="outline">
                <LogOut className="size-4" />
                Leave
              </Button>
            </div>
          </header>

          <div className="grid min-h-0 flex-1 gap-4 p-4 md:p-6">
            <div className="flex flex-wrap items-center justify-between gap-3 rounded-[1.5rem] border border-border/70 bg-background/75 px-4 py-3">
              <div>
                <p className="text-sm font-semibold">{user?.email}</p>
                <p className="text-xs text-muted-foreground">Note save after 2 heartbeats of quiet.</p>
              </div>

              <div className="flex items-center gap-2">
                {draft.id && (
                  <Button
                    disabled={deleteNoteMutation.isPending}
                    onClick={() => draft.id && deleteNoteMutation.mutate(draft.id)}
                    size="sm"
                    variant="ghost"
                  >
                    <Trash2 className="size-4" />
                    Delete
                  </Button>
                )}
              </div>
            </div>

            <div className="flex flex-wrap gap-2 rounded-[1.5rem] border border-border/70 bg-background/75 p-3">
              {availableTags.map((tag) => {
                const attached = noteTagSet.has(tag.name)
                return (
                  <button
                    key={tag.id}
                    className={`rounded-full border px-3 py-1.5 text-xs font-medium transition ${
                      attached
                        ? 'border-primary bg-primary text-primary-foreground'
                        : 'border-border bg-card hover:bg-secondary'
                    }`}
                    disabled={!draft.id || toggleTagMutation.isPending}
                    onClick={() => toggleTagMutation.mutate({ tagId: tag.id, attached })}
                    type="button"
                  >
                    {tag.name}
                  </button>
                )
              })}
            </div>

            <div className="hidden min-h-0 flex-1 gap-4 lg:grid lg:grid-cols-2">
              <EditorPanel draft={draft} setDraft={setDraft} />
              <PreviewPanel draft={draft} />
            </div>

            <div className="min-h-0 flex-1 lg:hidden">
              <Tabs className="h-full" defaultValue="editor">
                <TabsList className="mb-3">
                  <TabsTrigger value="editor">Editor</TabsTrigger>
                  <TabsTrigger value="preview">Preview</TabsTrigger>
                </TabsList>
                <TabsContent className="h-[calc(100%-2.75rem)]" value="editor">
                  <EditorPanel draft={draft} setDraft={setDraft} />
                </TabsContent>
                <TabsContent className="h-[calc(100%-2.75rem)]" value="preview">
                  <PreviewPanel draft={draft} />
                </TabsContent>
              </Tabs>
            </div>
          </div>
        </div>
      </div>

      <Sheet onOpenChange={setSidebarOpen} open={sidebarOpen}>
        <SheetContent className="bg-sidebar p-0" side="left">
          <SheetHeader className="sr-only">
            <SheetTitle>Notes</SheetTitle>
            <SheetDescription>Browse notes and filters</SheetDescription>
          </SheetHeader>
          {sidebar}
        </SheetContent>
      </Sheet>

      <Dialog onOpenChange={setIsTagDialogOpen} open={isTagDialogOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Make new tag</DialogTitle>
            <DialogDescription>
              Tag name use small letters, numbers, or dashes. No space creature.
            </DialogDescription>
          </DialogHeader>
          <div className="space-y-2">
            <Input
              placeholder="like study-notes"
              value={newTagName}
              onChange={(event) => setNewTagName(event.target.value)}
            />
          </div>
          <DialogFooter showCloseButton>
            <Button disabled={createTagMutation.isPending} onClick={() => createTagMutation.mutate(newTagName)}>
              {createTagMutation.isPending ? 'Making...' : 'Make tag'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  )
}

function EditorPanel({
  draft,
  setDraft,
}: {
  draft: DraftNote
  setDraft: React.Dispatch<React.SetStateAction<DraftNote>>
}) {
  return (
    <div className="flex min-h-0 flex-col overflow-hidden rounded-[1.6rem] border border-border/70 bg-background/75">
      <div className="border-b border-border/70 px-4 py-3">
        <Input
          className="border-0 bg-transparent px-0 text-2xl font-bold tracking-tight shadow-none focus-visible:ring-0"
          placeholder="Untitled"
          value={draft.title}
          onChange={(event) =>
            setDraft((current) => ({
              ...current,
              title: event.target.value,
            }))
          }
        />
      </div>
      <div className="min-h-0 flex-1">
        <CodeMirror
          basicSetup={{
            foldGutter: false,
            lineNumbers: false,
            highlightActiveLine: false,
            highlightActiveLineGutter: false,
          }}
          className="h-full text-sm"
          extensions={[markdown()]}
          height="100%"
          placeholder="Write cave marks here..."
          theme={oneDark}
          value={draft.content}
          onChange={(value) =>
            setDraft((current) => ({
              ...current,
              content: value,
            }))
          }
        />
      </div>
    </div>
  )
}

function PreviewPanel({ draft }: { draft: DraftNote }) {
  return (
    <ScrollArea className="min-h-0 rounded-[1.6rem] border border-border/70 bg-background/75">
      <div className="mx-auto max-w-3xl p-6 md:p-8">
        <div className="mb-6 flex flex-wrap gap-2">
          {draft.tags.map((tag) => (
            <Badge key={tag} variant="outline">
              {tag}
            </Badge>
          ))}
        </div>
        <div className="markdown">
          <Markdown rehypePlugins={[rehypeHighlight]} remarkPlugins={[remarkGfm]}>
            {draft.content || '# Empty cave\n\nStart writing on left side.'}
          </Markdown>
        </div>
      </div>
    </ScrollArea>
  )
}
