using System;

namespace Axinom.Cpix
{
	public sealed class ContentKeyPeriod : Entity
	{
		/// <summary>
		/// Gets or sets the ID of the content key period. This must be unique
		/// within the scope of this document and the value must be a valid XML
		/// ID.
		/// </summary>
		public string Id { get; set; }

		/// <summary>
		/// Gets or sets the numerical index for the key period. Indexes increase and
		/// roll over to 0 after the maximum unsigned 32-bit value (4294967295), so
		/// valid values are 0 to 4294967295. Can be combined with any of the time
		/// attributes.
		/// </summary>
		public long? Index { get; set; }

		/// <summary>
		/// Gets or sets a string identifier for the key period. For example, it can
		/// match a SCTE-35 segmentation_event_id. Can be combined with any of the time
		/// attributes.
		/// </summary>
		public string Label { get; set; }

		/// <summary>
		/// Gets or sets the wall clock start time of the period, for live content.
		/// Must be combined with either <see cref="End"/> or <see cref="Duration"/>.
		/// </summary>
		public DateTimeOffset? Start { get; set; }

		/// <summary>
		/// Gets or sets the wall clock end time of the period (exclusive), for live
		/// content. Must be combined with <see cref="Start"/>.
		/// </summary>
		public DateTimeOffset? End { get; set; }

		/// <summary>
		/// Gets or sets the start time of the period, for VOD content. Must be combined
		/// with either <see cref="EndOffset"/> or <see cref="Duration"/>.
		/// </summary>
		public TimeSpan? StartOffset { get; set; }

		/// <summary>
		/// Gets or sets the end time of the period (exclusive), for VOD content. Must be
		/// combined with <see cref="StartOffset"/>.
		/// </summary>
		public TimeSpan? EndOffset { get; set; }

		/// <summary>
		/// Gets or sets the duration of the period, for live and VOD content. Must be
		/// combined with either <see cref="Start"/> or <see cref="StartOffset"/>.
		/// </summary>
		public TimeSpan? Duration { get; set; }

		internal override void ValidateNewEntity(CpixDocument document)
		{
			ValidateEntity();

			// Only checked for new periods, to stay lenient with documents made by others.
			if (Index < 0 || Index > uint.MaxValue)
				throw new InvalidCpixDataException($"The index of a content key period must be between 0 and {uint.MaxValue}.");

			if (Start != null && End != null && End <= Start)
				throw new InvalidCpixDataException("The end of a content key period must be later than its start.");

			if (StartOffset < TimeSpan.Zero)
				throw new InvalidCpixDataException("The start offset of a content key period must not be negative.");

			if (StartOffset != null && EndOffset != null && EndOffset <= StartOffset)
				throw new InvalidCpixDataException("The end offset of a content key period must be later than its start offset.");

			if (Duration <= TimeSpan.Zero)
				throw new InvalidCpixDataException("The duration of a content key period must be positive.");
		}

		internal override void ValidateLoadedEntity(CpixDocument document)
		{
			ValidateEntity();
		}

		private void ValidateEntity()
		{
			// The CPIX 2.4 spec allows exactly these combinations of the time attributes:
			// start + end, start + duration, startOffset + endOffset, startOffset + duration.
			// Index and label are independent of them. Without any time attributes, the
			// period is identified only by its index or label.
			var hasTimeAttributes = Start != null || End != null || StartOffset != null || EndOffset != null || Duration != null;

			if (hasTimeAttributes)
			{
				var isLivePeriod = Start != null && StartOffset == null && EndOffset == null && (End != null ^ Duration != null);
				var isVodPeriod = StartOffset != null && Start == null && End == null && (EndOffset != null ^ Duration != null);

				if (!isLivePeriod && !isVodPeriod)
				{
					throw new InvalidCpixDataException("A content key period must use one of these combinations of time attributes: " +
						"start and end, start and duration, startOffset and endOffset, or startOffset and duration.");
				}
			}
			else if (Index == null && Label == null)
			{
				throw new InvalidCpixDataException("A content key period must have an index, a label, or one of the allowed combinations of time attributes.");
			}
		}
	}
}