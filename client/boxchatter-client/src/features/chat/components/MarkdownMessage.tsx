import { lazy, Suspense, useState, type ReactNode } from 'react';
import { ActionIcon, Box, Text, Tooltip } from '@mantine/core';
import { Check, Copy } from 'lucide-react';
import classes from '@/features/chat/components/Chat.module.css';

const LazyReactMarkdown = lazy(async () => {
  const [{ default: ReactMarkdown }, { default: remarkGfm }] = await Promise.all([
    import('react-markdown'),
    import('remark-gfm'),
  ]);

  function MarkdownRenderer({ content }: { content: string }) {
    return (
      <ReactMarkdown
        remarkPlugins={[remarkGfm]}
        components={{
          a: ({ href, children }) => (
            <a href={href} target="_blank" rel="noopener noreferrer">
              {children}
            </a>
          ),
          code: ({ className, children, ...props }) => {
            const isBlock = Boolean(className) || String(children ?? '').includes('\n');
            if (!isBlock) {
              return (
                <code className={classes.mdInlineCode} {...props}>
                  {children}
                </code>
              );
            }
            return <CodeBlock className={className}>{children}</CodeBlock>;
          },
          pre: ({ children }) => <>{children}</>,
        }}
      >
        {content}
      </ReactMarkdown>
    );
  }

  return { default: MarkdownRenderer };
});

interface MarkdownMessageProps {
  content: string;
}

function CodeBlock({ children, className }: { children?: ReactNode; className?: string }) {
  const [copied, setCopied] = useState(false);
  const codeText = String(children ?? '').replace(/\n$/, '');
  const languageMatch = /language-(\w+)/.exec(className ?? '');
  const language = languageMatch?.[1] ?? 'code';

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(codeText);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 1800);
    } catch {
      // Ignore clipboard errors in restricted contexts
    }
  };

  return (
    <Box className={classes.mdCodeBlock}>
      <Box className={classes.mdCodeHeader}>
        <span>{language}</span>
        <Tooltip label={copied ? 'Đã sao chép' : 'Sao chép mã'} withArrow>
          <ActionIcon
            size="xs"
            variant="subtle"
            color={copied ? 'teal' : 'gray'}
            onClick={() => void handleCopy()}
            aria-label="Sao chép đoạn mã"
          >
            {copied ? <Check size={12} /> : <Copy size={12} />}
          </ActionIcon>
        </Tooltip>
      </Box>
      <pre className={classes.mdPre}>
        <code className={className}>{codeText}</code>
      </pre>
    </Box>
  );
}

export function MarkdownMessage({ content }: MarkdownMessageProps) {
  return (
    <Box className={classes.mdContent}>
      <Suspense fallback={<Text size="sm" style={{ whiteSpace: 'pre-wrap' }}>{content}</Text>}>
        <LazyReactMarkdown content={content} />
      </Suspense>
    </Box>
  );
}
